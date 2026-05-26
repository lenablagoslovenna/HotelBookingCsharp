using System;
using System.Data;
using System.IO;
using System.Text;
using System.Windows;
using MySql.Data.MySqlClient;
using Microsoft.Win32;

namespace HotelBooking
{
    public partial class BackupRestoreWindow : Window
    {
        private readonly string _connectionString;

        private string _host = "localhost";
        private string _user = "root";
        private string _pass = "";
        private string _db = "hotelbooking";

        public BackupRestoreWindow(string connectionString)
        {
            InitializeComponent();
            _connectionString = connectionString;
            ParseConnectionString(connectionString);
        }

        // ── Создание резервной копии ─────────────────────────────────────────
        private void BtnBackup_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "SQL файл (*.sql)|*.sql",
                FileName = $"backup_{_db}_{DateTime.Now:yyyyMMdd_HHmmss}.sql"
            };

            if (dlg.ShowDialog() != true) return;

            string outputPath = dlg.FileName;

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    var sb = new StringBuilder();

                    sb.AppendLine("-- HotelBooking Backup");
                    sb.AppendLine($"-- Date: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
                    sb.AppendLine($"-- Database: {_db}");
                    sb.AppendLine();
                    sb.AppendLine("SET FOREIGN_KEY_CHECKS=0;");
                    sb.AppendLine();

                    var tables = new System.Collections.Generic.List<string>();
                    using (var cmd = new MySqlCommand("SHOW TABLES", conn))
                    using (var reader = cmd.ExecuteReader())
                        while (reader.Read())
                            tables.Add(reader.GetString(0));

                    foreach (string table in tables)
                    {
                        sb.AppendLine($"-- Table: {table}");
                        sb.AppendLine($"DROP TABLE IF EXISTS `{table}`;");

                        string createSql = "";
                        using (var cmd = new MySqlCommand($"SHOW CREATE TABLE `{table}`", conn))
                        using (var reader = cmd.ExecuteReader())
                            if (reader.Read())
                                createSql = reader.GetString(1);

                        sb.AppendLine(createSql + ";");
                        sb.AppendLine();

                        var dt = new DataTable();
                        using (var da = new MySqlDataAdapter($"SELECT * FROM `{table}`", conn))
                            da.Fill(dt);

                        if (dt.Rows.Count > 0)
                        {
                            sb.AppendLine($"INSERT INTO `{table}` VALUES");
                            for (int i = 0; i < dt.Rows.Count; i++)
                            {
                                var row = dt.Rows[i];
                                var values = new System.Collections.Generic.List<string>();
                                foreach (DataColumn col in dt.Columns)
                                {
                                    if (row[col] == DBNull.Value)
                                    {
                                        values.Add("NULL");
                                    }
                                    else if (col.DataType == typeof(DateTime))
                                    {
                                        // Форматируем дату в MySQL формат
                                        var dt2 = Convert.ToDateTime(row[col]);
                                        values.Add($"'{dt2:yyyy-MM-dd HH:mm:ss}'");
                                    }
                                    else if (col.DataType == typeof(string))
                                    {
                                        values.Add($"'{MySqlHelper.EscapeString(row[col].ToString())}'");
                                    }
                                    else
                                    {
                                        values.Add(row[col].ToString());
                                    }
                                }
                                string line = $"({string.Join(", ", values)})";
                                sb.AppendLine(i < dt.Rows.Count - 1 ? line + "," : line + ";");
                            }
                            sb.AppendLine();
                        }
                    }

                    sb.AppendLine("SET FOREIGN_KEY_CHECKS=1;");

                    File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show($"Резервная копия успешно создана:\n{outputPath}",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Восстановление данных ────────────────────────────────────────────
        private void BtnRestore_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "SQL файл (*.sql)|*.sql"
            };

            if (dlg.ShowDialog() != true) return;

            var confirm = MessageBox.Show(
                "Восстановление перезапишет все текущие данные!\nПродолжить?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                string sql = File.ReadAllText(dlg.FileName, Encoding.UTF8);

                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    var script = new MySqlScript(conn, sql);
                    script.Execute();
                }

                MessageBox.Show("Данные успешно восстановлены!",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка восстановления:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Парсинг строки подключения ───────────────────────────────────────
        private void ParseConnectionString(string cs)
        {
            foreach (var part in cs.Split(';'))
            {
                var kv = part.Trim().Split('=');
                if (kv.Length != 2) continue;
                switch (kv[0].Trim().ToLower())
                {
                    case "server": _host = kv[1].Trim(); break;
                    case "uid":
                    case "user id": _user = kv[1].Trim(); break;
                    case "password":
                    case "pwd": _pass = kv[1].Trim(); break;
                    case "database": _db = kv[1].Trim(); break;
                }
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    }
}