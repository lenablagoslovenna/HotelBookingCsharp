using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HotelBooking
{
    public partial class AddGuestWindow : Window
    {
        private readonly string _conn;
        private int _maxPhoneDigits = 8; // Молдова: 8 цифр после кода страны

        // Структура стран
        private readonly List<(string Name, string Code, int Digits)> _countries = new List<(string, string, int)>
        {
            ("Молдова (+373)",        "+373",  8),
            ("Россия (+7)",           "+7",   10),
            ("Румыния (+40)",         "+40",   9),
            ("Украина (+380)",        "+380",  9),
            ("Германия (+49)",        "+49",  10),
            ("Франция (+33)",         "+33",   9),
            ("США (+1)",              "+1",   10),
            ("Великобритания (+44)",  "+44",  10),
            ("Италия (+39)",          "+39",  10),
            ("Испания (+34)",         "+34",   9),
        };

        public AddGuestWindow(string connectionString)
        {
            InitializeComponent();
            _conn = connectionString;
            LoadCountries();
        }

        private void LoadCountries()
        {
            foreach (var c in _countries)
                CmbCountry.Items.Add(c.Name);
            CmbCountry.SelectedIndex = 0; // Молдова по умолчанию
        }

        private void CmbCountry_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbCountry.SelectedIndex < 0) return;
            var country = _countries[CmbCountry.SelectedIndex];
            _maxPhoneDigits = country.Digits;
            TxtPhone.Text = "";
            TxtPhone.MaxLength = country.Digits;
        }

        // Только буквы
        private void LettersOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"^[a-zA-Zа-яА-ЯёЁ\- ]+$");
        }

        // Только цифры
        private void DigitsOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"^\d+$");
        }

        // Только цифры для телефона
        private void PhoneDigits_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"^\d+$");
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Валидация
            if (string.IsNullOrWhiteSpace(TxtFirstName.Text))
            { MessageBox.Show("Введите имя.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (string.IsNullOrWhiteSpace(TxtLastName.Text))
            { MessageBox.Show("Введите фамилию.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (TxtIDNP.Text.Length != 13)
            { MessageBox.Show("IDNP должен содержать ровно 13 цифр.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (string.IsNullOrWhiteSpace(TxtEmail.Text) || !TxtEmail.Text.Contains("@"))
            { MessageBox.Show("Введите корректный email.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (TxtPhone.Text.Length != _maxPhoneDigits)
            { MessageBox.Show($"Номер телефона должен содержать {_maxPhoneDigits} цифр (без кода страны).", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            var country = _countries[CmbCountry.SelectedIndex];
            string fullPhone = country.Code + TxtPhone.Text;

            try
            {
                using (var conn = new MySqlConnection(_conn))
                {
                    conn.Open();
                    var cmd = new MySqlCommand(
                        "INSERT INTO guest (first_name, last_name, IDNP, email, phone) VALUES (@fn, @ln, @idnp, @email, @phone)",
                        conn);
                    cmd.Parameters.AddWithValue("@fn", TxtFirstName.Text.Trim());
                    cmd.Parameters.AddWithValue("@ln", TxtLastName.Text.Trim());
                    cmd.Parameters.AddWithValue("@idnp", TxtIDNP.Text.Trim());
                    cmd.Parameters.AddWithValue("@email", TxtEmail.Text.Trim());
                    cmd.Parameters.AddWithValue("@phone", fullPhone);
                    cmd.ExecuteNonQuery();
                }
                MessageBox.Show("Гость успешно добавлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}