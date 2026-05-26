using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using MySql.Data.MySqlClient;
using System.Windows;
using System.Windows.Controls;

namespace HotelBooking
{
    public partial class MainWindow : Window
    {
        private string _connectionString;
        private string _currentTable = "guest";
        private DataTable _fullData;

        public MainWindow()
        {
            InitializeComponent();
            _connectionString = ConfigurationManager.ConnectionStrings["HotelDB"].ConnectionString;
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            SetActiveNavButton(BtnGuest);
            LoadGuestTable();
            _currentTable = "guest";
        }

        // ─── Аватарка / смена аккаунта ────────────────────────────────────

        private void AvatarBtn_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            AvatarPopup.IsOpen = !AvatarPopup.IsOpen;
        }

        private void BtnSwitchAccount_Click(object sender, RoutedEventArgs e)
        {
            AvatarPopup.IsOpen = false;
            var login = new LoginWindow();
            login.Show();
            Close();
        }

        // ─── Загрузка таблиц ───────────────────────────────────────────────

        private void LoadGuestTable()
        {
            _currentTable = "guest";
            SearchBox.Text = "";
            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    var da = new MySqlDataAdapter(
                        "SELECT guest_id AS ID, first_name AS Имя, last_name AS Фамилия, IDNP, email AS Email, phone AS Телефон, pwd_hash AS Пароль FROM guest ORDER BY guest_id",
                        conn);
                    _fullData = new DataTable();
                    da.Fill(_fullData);
                }
                SetupGuestColumns();
                MainDataGrid.ItemsSource = _fullData.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки гостей:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SetupGuestColumns()
        {
            MainDataGrid.Columns.Clear();
            MainDataGrid.AutoGenerateColumns = false;
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Имя", Binding = new System.Windows.Data.Binding("Имя"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Фамилия", Binding = new System.Windows.Data.Binding("Фамилия"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "IDNP", Binding = new System.Windows.Data.Binding("IDNP"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Email", Binding = new System.Windows.Data.Binding("Email"), Width = new DataGridLength(1.5, DataGridLengthUnitType.Star) });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Телефон", Binding = new System.Windows.Data.Binding("Телефон"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Пароль", Binding = new System.Windows.Data.Binding("Пароль"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        }

        private void LoadHotelTable()
        {
            _currentTable = "hotel";
            SearchBox.Text = "";
            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    var da = new MySqlDataAdapter(
                        "SELECT hotel_id AS ID, nazvanie AS Название, adres AS Адрес, rating AS Рейтинг, price_standard AS Стандарт, price_lux AS Люкс, price_econom AS Эконом, price_family AS Семейный FROM hotel ORDER BY hotel_id",
                        conn);
                    _fullData = new DataTable();
                    da.Fill(_fullData);
                }
                SetupHotelColumns();
                MainDataGrid.ItemsSource = _fullData.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки отелей:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SetupHotelColumns()
        {
            MainDataGrid.Columns.Clear();
            MainDataGrid.AutoGenerateColumns = false;
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Название", Binding = new System.Windows.Data.Binding("Название"), Width = new DataGridLength(1.5, DataGridLengthUnitType.Star) });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Адрес", Binding = new System.Windows.Data.Binding("Адрес"), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Рейтинг", Binding = new System.Windows.Data.Binding("Рейтинг"), Width = 70 });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Стандарт", Binding = new System.Windows.Data.Binding("Стандарт"), Width = 80 });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Люкс", Binding = new System.Windows.Data.Binding("Люкс"), Width = 80 });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Эконом", Binding = new System.Windows.Data.Binding("Эконом"), Width = 80 });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Семейный", Binding = new System.Windows.Data.Binding("Семейный"), Width = 80 });
        }

        private void LoadBookingTable()
        {
            _currentTable = "booking";
            SearchBox.Text = "";
            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    var query = @"
                        SELECT b.booking_id AS КодБрони,
                               b.guest_id AS IDГостя,
                               CONCAT(g.first_name, ' ', g.last_name) AS Гость,
                               b.hotel_id AS IDОтеля,
                               h.nazvanie AS Отель,
                               b.adults AS Взрослых,
                               b.children AS Детей,
                               b.room_type AS ТипНомера,
                               DATE_FORMAT(b.check_in,  '%d-%m-%Y') AS ДатаВъезда,
                               DATE_FORMAT(b.check_out, '%d-%m-%Y') AS ДатаВыезда,
                               DATE_FORMAT(b.booking_date, '%d-%m-%Y') AS ДатаБрони,
                               b.summa AS Сумма
                        FROM booking b
                        JOIN guest g ON b.guest_id = g.guest_id
                        JOIN hotel h ON b.hotel_id = h.hotel_id
                        ORDER BY b.booking_id";
                    var da = new MySqlDataAdapter(query, conn);
                    _fullData = new DataTable();
                    da.Fill(_fullData);
                }
                SetupBookingColumns();
                MainDataGrid.ItemsSource = _fullData.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки броней:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SetupBookingColumns()
        {
            MainDataGrid.Columns.Clear();
            MainDataGrid.AutoGenerateColumns = false;
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Гость", Binding = new System.Windows.Data.Binding("Гость"), Width = new DataGridLength(1.2, DataGridLengthUnitType.Star) });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Отель", Binding = new System.Windows.Data.Binding("Отель"), Width = new DataGridLength(1.5, DataGridLengthUnitType.Star) });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Взрослых", Binding = new System.Windows.Data.Binding("Взрослых"), Width = 80 });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Детей", Binding = new System.Windows.Data.Binding("Детей"), Width = 65 });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Тип номера", Binding = new System.Windows.Data.Binding("ТипНомера"), Width = 110 });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Дата въезда", Binding = new System.Windows.Data.Binding("ДатаВъезда"), Width = 100 });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Дата выезда", Binding = new System.Windows.Data.Binding("ДатаВыезда"), Width = 100 });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Дата брони", Binding = new System.Windows.Data.Binding("ДатаБрони"), Width = 100 });
            MainDataGrid.Columns.Add(new DataGridTextColumn { Header = "Сумма", Binding = new System.Windows.Data.Binding("Сумма"), Width = 90 });
        }

        // ─── Навигационные кнопки ──────────────────────────────────────────

        private void SetActiveNavButton(Button active)
        {
            var activeStyle = (Style)FindResource("NavButtonActive");
            var normalStyle = (Style)FindResource("NavButton");
            BtnGuest.Style = (active == BtnGuest) ? activeStyle : normalStyle;
            BtnHotel.Style = (active == BtnHotel) ? activeStyle : normalStyle;
            BtnBooking.Style = (active == BtnBooking) ? activeStyle : normalStyle;
        }

        private void BtnGuest_Click(object sender, RoutedEventArgs e) { SetActiveNavButton(BtnGuest); LoadGuestTable(); }
        private void BtnHotel_Click(object sender, RoutedEventArgs e) { SetActiveNavButton(BtnHotel); LoadHotelTable(); }
        private void BtnBooking_Click(object sender, RoutedEventArgs e) { SetActiveNavButton(BtnBooking); LoadBookingTable(); }

        // ─── Поиск ─────────────────────────────────────────────────────────

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_fullData == null) return;
            string q = SearchBox.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(q))
            {
                MainDataGrid.ItemsSource = _fullData.DefaultView;
                return;
            }

            var filtered = _fullData.Clone();
            foreach (DataRow row in _fullData.Rows)
            {
                foreach (var item in row.ItemArray)
                {
                    if (item != null && item.ToString().ToLower().Contains(q))
                    {
                        filtered.ImportRow(row);
                        break;
                    }
                }
            }
            MainDataGrid.ItemsSource = filtered.DefaultView;
        }

        // ─── Кнопка Добавить ──────────────────────────────────────────────

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTable == "guest")
            {
                var dlg = new AddGuestWindow(_connectionString);
                if (dlg.ShowDialog() == true) LoadGuestTable();
            }
            else if (_currentTable == "hotel")
            {
                var dlg = new AddHotelWindow(_connectionString);
                if (dlg.ShowDialog() == true) LoadHotelTable();
            }
            else if (_currentTable == "booking")
            {
                var dlg = new AddBookingWindow(_connectionString);
                if (dlg.ShowDialog() == true) LoadBookingTable();
            }
        }

        // ─── Кнопка Print ──────────────────────────────────────────────────

        private void BtnPrint_Click(object sender, RoutedEventArgs e)
        {
            if (_fullData == null || _fullData.Rows.Count == 0)
            {
                MessageBox.Show("Нет данных для печати.", "Печать", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string title;
            if (_currentTable == "guest") title = "Список гостей";
            else if (_currentTable == "hotel") title = "Список отелей";
            else if (_currentTable == "booking") title = "Список бронирований";
            else title = "Отчёт";

            DataTable dataToPrint = GetCurrentDisplayData();
            var preview = new PrintPreviewWindow(dataToPrint, title) { Owner = this };
            preview.ShowDialog();
        }

        private DataTable GetCurrentDisplayData()
        {
            if (MainDataGrid.ItemsSource is DataView dv)
                return dv.ToTable();
            return _fullData ?? new DataTable();
        }

        // ─── Кнопка Редактировать ─────────────────────────────────────────

        private void BtnRedact_Click(object sender, RoutedEventArgs e)
        {
            if (MainDataGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите запись для редактирования.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var row = (MainDataGrid.SelectedItem as DataRowView)?.Row;
            if (row == null) return;

            if (_currentTable == "guest")
            {
                int id = Convert.ToInt32(row["ID"]);
                var dlg = new EditGuestWindow(_connectionString, id);
                if (dlg.ShowDialog() == true) LoadGuestTable();
            }
            else if (_currentTable == "hotel")
            {
                int id = Convert.ToInt32(row["ID"]);
                var dlg = new EditHotelWindow(_connectionString, id);
                if (dlg.ShowDialog() == true) LoadHotelTable();
            }
            else if (_currentTable == "booking")
            {
                int id = Convert.ToInt32(row["КодБрони"]);
                var dlg = new EditBookingWindow(_connectionString, id);
                if (dlg.ShowDialog() == true) LoadBookingTable();
            }
        }

        // ─── Кнопка Удалить ───────────────────────────────────────────────

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (MainDataGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите запись для удаления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var row = (MainDataGrid.SelectedItem as DataRowView)?.Row;
            if (row == null) return;

            if (_currentTable == "guest")
            {
                int id = Convert.ToInt32(row["ID"]);
                string name = row["Имя"] + " " + row["Фамилия"];

                var res = MessageBox.Show(
                    $"Вы уверены, что хотите удалить данного гостя?\n\n{name}\n\nВсе связанные брони также будут удалены.",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res != MessageBoxResult.Yes) return;

                try
                {
                    using (var conn = new MySqlConnection(_connectionString))
                    {
                        conn.Open();
                        var cmd = new MySqlCommand("sp_DeleteGuest", conn) { CommandType = CommandType.StoredProcedure };
                        cmd.Parameters.AddWithValue("@p_guest_id", id);
                        cmd.ExecuteNonQuery();
                    }
                    LoadGuestTable();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка удаления:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else if (_currentTable == "hotel")
            {
                int id = Convert.ToInt32(row["ID"]);
                string name = row["Название"].ToString();

                try
                {
                    using (var conn = new MySqlConnection(_connectionString))
                    {
                        conn.Open();

                        var checkCmd = new MySqlCommand("sp_CheckHotelUsage", conn) { CommandType = CommandType.StoredProcedure };
                        checkCmd.Parameters.AddWithValue("@p_hotel_id", id);
                        var isUsedParam = new MySqlParameter("@p_is_used", MySqlDbType.Bit) { Direction = ParameterDirection.Output };
                        checkCmd.Parameters.Add(isUsedParam);
                        checkCmd.ExecuteNonQuery();

                        bool isUsed = Convert.ToBoolean(isUsedParam.Value);
                        if (isUsed)
                        {
                            MessageBox.Show("Удаление невозможно, так как отель используется.",
                                "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        var res = MessageBox.Show($"Вы уверены, что хотите удалить этот отель?\n\n{name}",
                            "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);
                        if (res != MessageBoxResult.Yes) return;

                        var delCmd = new MySqlCommand("sp_DeleteHotel", conn) { CommandType = CommandType.StoredProcedure };
                        delCmd.Parameters.AddWithValue("@p_hotel_id", id);
                        delCmd.ExecuteNonQuery();
                    }
                    LoadHotelTable();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка удаления:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else if (_currentTable == "booking")
            {
                int id = Convert.ToInt32(row["КодБрони"]);

                var res = MessageBox.Show($"Вы уверены, что хотите удалить данную бронь?\n\nКод брони: {id}",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res != MessageBoxResult.Yes) return;

                try
                {
                    using (var conn = new MySqlConnection(_connectionString))
                    {
                        conn.Open();
                        var cmd = new MySqlCommand("sp_DeleteBooking", conn) { CommandType = CommandType.StoredProcedure };
                        cmd.Parameters.AddWithValue("@p_booking_id", id);
                        cmd.ExecuteNonQuery();
                    }
                    LoadBookingTable();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка удаления:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnDashboard_Click(object sender, RoutedEventArgs e)
        {
            new DashboardWindow(_connectionString) { Owner = this }.ShowDialog();
        }
        private void BtnBackup_Click(object sender, RoutedEventArgs e)
        {
            new BackupRestoreWindow(_connectionString) { Owner = this }.ShowDialog();
        }

        public static string GetConnectionString() =>
            ConfigurationManager.ConnectionStrings["HotelDB"].ConnectionString;
    }
}