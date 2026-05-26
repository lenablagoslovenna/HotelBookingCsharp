using System;
using MySql.Data.MySqlClient;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;

namespace HotelBooking
{
    public partial class EditGuestWindow : Window
    {
        private readonly string _conn;
        private readonly int _guestId;

        public EditGuestWindow(string connectionString, int guestId)
        {
            InitializeComponent();
            _conn = connectionString;
            _guestId = guestId;
            LoadGuest();
        }

        private void LoadGuest()
        {
            try
            {
                using (var conn = new MySqlConnection(_conn))
                {
                    conn.Open();
                    var cmd = new MySqlCommand("SELECT first_name, last_name, IDNP, email, phone FROM guest WHERE guest_id = @id", conn);
                    cmd.Parameters.AddWithValue("@id", _guestId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            TxtFirstName.Text = r["first_name"].ToString();
                            TxtLastName.Text = r["last_name"].ToString();
                            TxtIDNP.Text = r["IDNP"].ToString();
                            TxtEmail.Text = r["email"].ToString();
                            TxtPhone.Text = r["phone"].ToString();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки данных:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LettersOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"^[a-zA-Zа-яА-ЯёЁ\- ]+$");
        }

        private void DigitsOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"^\d+$");
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtFirstName.Text))
            { MessageBox.Show("Введите имя.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (string.IsNullOrWhiteSpace(TxtLastName.Text))
            { MessageBox.Show("Введите фамилию.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (TxtIDNP.Text.Length != 13)
            { MessageBox.Show("IDNP должен содержать ровно 13 цифр.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (string.IsNullOrWhiteSpace(TxtEmail.Text) || !TxtEmail.Text.Contains("@"))
            { MessageBox.Show("Введите корректный email.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (string.IsNullOrWhiteSpace(TxtPhone.Text))
            { MessageBox.Show("Введите телефон.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            try
            {
                using (var conn = new MySqlConnection(_conn))
                {
                    conn.Open();
                    var cmd = new MySqlCommand(
                        "UPDATE guest SET first_name=@fn, last_name=@ln, IDNP=@idnp, email=@email, phone=@phone WHERE guest_id=@id",
                        conn);
                    cmd.Parameters.AddWithValue("@fn", TxtFirstName.Text.Trim());
                    cmd.Parameters.AddWithValue("@ln", TxtLastName.Text.Trim());
                    cmd.Parameters.AddWithValue("@idnp", TxtIDNP.Text.Trim());
                    cmd.Parameters.AddWithValue("@email", TxtEmail.Text.Trim());
                    cmd.Parameters.AddWithValue("@phone", TxtPhone.Text.Trim());
                    cmd.Parameters.AddWithValue("@id", _guestId);
                    cmd.ExecuteNonQuery();
                }
                MessageBox.Show("Данные гостя обновлены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}