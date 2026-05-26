using System;
using System.Configuration;
using MySql.Data.MySqlClient;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;

namespace HotelBooking
{
    public partial class LoginWindow : Window
    {
        private bool _loginPwdVisible = false;
        private bool _regPwd1Visible = false;
        private bool _regPwd2Visible = false;

        private string ConnStr => ConfigurationManager.ConnectionStrings["HotelDB"].ConnectionString;

        public LoginWindow()
        {
            InitializeComponent();

            PasswordBox.PasswordChanged += (s, e) =>
                PwdPlaceholder.Visibility = PasswordBox.Password.Length == 0
                    ? Visibility.Visible : Visibility.Collapsed;

            RegPasswordBox.PasswordChanged += (s, e) =>
                RegPwd1Placeholder.Visibility = RegPasswordBox.Password.Length == 0
                    ? Visibility.Visible : Visibility.Collapsed;

            RegPasswordBox2.PasswordChanged += (s, e) =>
                RegPwd2Placeholder.Visibility = RegPasswordBox2.Password.Length == 0
                    ? Visibility.Visible : Visibility.Collapsed;

            // Имя и Фамилия — только буквы, без цифр
            RegFirstNameBox.PreviewTextInput += (s, e) =>
            {
                e.Handled = !Regex.IsMatch(e.Text, @"^[a-zA-Zа-яА-ЯёЁ\s\-]+$");
            };
            RegLastNameBox.PreviewTextInput += (s, e) =>
            {
                e.Handled = !Regex.IsMatch(e.Text, @"^[a-zA-Zа-яА-ЯёЁ\s\-]+$");
            };

            // ИДНП — только цифры, максимум 14
            RegIdnpBox.PreviewTextInput += (s, e) =>
            {
                e.Handled = !Regex.IsMatch(e.Text, @"^\d$");
            };
            RegIdnpBox.TextChanged += (s, e) =>
            {
                if (RegIdnpBox.Text.Length > 14)
                {
                    RegIdnpBox.Text = RegIdnpBox.Text.Substring(0, 14);
                    RegIdnpBox.CaretIndex = 14;
                }
            };

            // Телефон — максимум 16 символов
            RegPhoneBox.PreviewTextInput += (s, e) =>
            {
                if (RegPhoneBox.Text.Length >= 16) e.Handled = true;
            };

            // Пароль — максимум 8 символов
            RegPasswordBox.PasswordChanged += (s, e) =>
            {
                if (RegPasswordBox.Password.Length > 8)
                    RegPasswordBox.Password = RegPasswordBox.Password.Substring(0, 8);
            };
            RegPasswordBox2.PasswordChanged += (s, e) =>
            {
                if (RegPasswordBox2.Password.Length > 8)
                    RegPasswordBox2.Password = RegPasswordBox2.Password.Substring(0, 8);
            };
            RegPasswordVisibleBox.TextChanged += (s, e) =>
            {
                if (RegPasswordVisibleBox.Text.Length > 8)
                    RegPasswordVisibleBox.Text = RegPasswordVisibleBox.Text.Substring(0, 8);
            };
            RegPasswordVisibleBox2.TextChanged += (s, e) =>
            {
                if (RegPasswordVisibleBox2.Text.Length > 8)
                    RegPasswordVisibleBox2.Text = RegPasswordVisibleBox2.Text.Substring(0, 8);
            };

            PasswordBox.PreviewKeyDown += (s, e) => { if (e.Key == Key.Enter) TryLogin(); };
            PasswordVisibleBox.PreviewKeyDown += (s, e) => { if (e.Key == Key.Enter) TryLogin(); };
            LoginBox.PreviewKeyDown += (s, e) => { if (e.Key == Key.Enter) TryLogin(); };

            PasswordVisibleBox.TextChanged += (s, e) => { if (_loginPwdVisible) PasswordBox.Password = PasswordVisibleBox.Text; };
            RegPasswordVisibleBox.TextChanged += (s, e) => { if (_regPwd1Visible) RegPasswordBox.Password = RegPasswordVisibleBox.Text; };
            RegPasswordVisibleBox2.TextChanged += (s, e) => { if (_regPwd2Visible) RegPasswordBox2.Password = RegPasswordVisibleBox2.Text; };
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

        private void BtnGoRegister_Click(object sender, RoutedEventArgs e)
        {
            LoginPanel.Visibility = Visibility.Collapsed;
            RegisterPanel.Visibility = Visibility.Visible;
            ErrorText.Text = "";
            // Меняем высоту и центрируем окно на экране
            var screen = System.Windows.SystemParameters.WorkArea;
            double newHeight = 860;
            Height = newHeight;
            Top = (screen.Height - newHeight) / 2;
            Left = (screen.Width - Width) / 2;
        }

        private void BtnGoLogin_Click(object sender, RoutedEventArgs e)
        {
            RegisterPanel.Visibility = Visibility.Collapsed;
            LoginPanel.Visibility = Visibility.Visible;
            RegErrorText.Text = "";
            // Возвращаем исходную высоту и центрируем
            var screen = System.Windows.SystemParameters.WorkArea;
            double newHeight = 600;
            Height = newHeight;
            Top = (screen.Height - newHeight) / 2;
            Left = (screen.Width - Width) / 2;
        }

        private void EyeBtnLogin_Click(object sender, RoutedEventArgs e)
        {
            _loginPwdVisible = !_loginPwdVisible;
            if (_loginPwdVisible)
            {
                PasswordVisibleBox.Text = PasswordBox.Password;
                PasswordBox.Visibility = Visibility.Collapsed;
                PwdPlaceholder.Visibility = Visibility.Collapsed;
                PasswordVisibleBox.Visibility = Visibility.Visible;
                PasswordVisibleBox.Focus();
                PasswordVisibleBox.CaretIndex = PasswordVisibleBox.Text.Length;
                EyeIconLogin.Text = "🙈";
            }
            else
            {
                PasswordBox.Password = PasswordVisibleBox.Text;
                PasswordVisibleBox.Visibility = Visibility.Collapsed;
                PasswordBox.Visibility = Visibility.Visible;
                PwdPlaceholder.Visibility = PasswordBox.Password.Length == 0
                                                    ? Visibility.Visible : Visibility.Collapsed;
                PasswordBox.Focus();
                EyeIconLogin.Text = "👁";
            }
        }

        private void EyeBtnReg1_Click(object sender, RoutedEventArgs e)
        {
            _regPwd1Visible = !_regPwd1Visible;
            if (_regPwd1Visible)
            {
                RegPasswordVisibleBox.Text = RegPasswordBox.Password;
                RegPasswordBox.Visibility = Visibility.Collapsed;
                RegPwd1Placeholder.Visibility = Visibility.Collapsed;
                RegPasswordVisibleBox.Visibility = Visibility.Visible;
                RegPasswordVisibleBox.Focus();
                RegPasswordVisibleBox.CaretIndex = RegPasswordVisibleBox.Text.Length;
                EyeIconReg1.Text = "🙈";
            }
            else
            {
                RegPasswordBox.Password = RegPasswordVisibleBox.Text;
                RegPasswordVisibleBox.Visibility = Visibility.Collapsed;
                RegPasswordBox.Visibility = Visibility.Visible;
                RegPwd1Placeholder.Visibility = RegPasswordBox.Password.Length == 0
                                                       ? Visibility.Visible : Visibility.Collapsed;
                RegPasswordBox.Focus();
                EyeIconReg1.Text = "👁";
            }
        }

        private void EyeBtnReg2_Click(object sender, RoutedEventArgs e)
        {
            _regPwd2Visible = !_regPwd2Visible;
            if (_regPwd2Visible)
            {
                RegPasswordVisibleBox2.Text = RegPasswordBox2.Password;
                RegPasswordBox2.Visibility = Visibility.Collapsed;
                RegPwd2Placeholder.Visibility = Visibility.Collapsed;
                RegPasswordVisibleBox2.Visibility = Visibility.Visible;
                RegPasswordVisibleBox2.Focus();
                RegPasswordVisibleBox2.CaretIndex = RegPasswordVisibleBox2.Text.Length;
                EyeIconReg2.Text = "🙈";
            }
            else
            {
                RegPasswordBox2.Password = RegPasswordVisibleBox2.Text;
                RegPasswordVisibleBox2.Visibility = Visibility.Collapsed;
                RegPasswordBox2.Visibility = Visibility.Visible;
                RegPwd2Placeholder.Visibility = RegPasswordBox2.Password.Length == 0
                                                        ? Visibility.Visible : Visibility.Collapsed;
                RegPasswordBox2.Focus();
                EyeIconReg2.Text = "👁";
            }
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e) => TryLogin();

        private void TryLogin()
        {
            string login = LoginBox.Text.Trim();
            string password = _loginPwdVisible ? PasswordVisibleBox.Text : PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                ErrorText.Text = "Введите логин/email и пароль.";
                return;
            }

            // ── Хардкод-аккаунты (admin и тестовый user) ─────────────────
            if (login == "admin" && password == "1111")
            {
                new MainWindow().Show();
                Close();
                return;
            }
            if (login == "user" && password == "2222")
            {
                new HotelsWindow(ConnStr, 0, "user").Show();
                Close();
                return;
            }

            // ── Обычные пользователи: вход по email ───────────────────────
            try
            {
                using (var conn = new MySqlConnection(ConnStr))
                {
                    conn.Open();
                    var cmd = new MySqlCommand(
                        "SELECT guest_id, email FROM guest WHERE email = @e AND pwd_hash = @p",
                        conn);
                    cmd.Parameters.AddWithValue("@e", login);
                    cmd.Parameters.AddWithValue("@p", password);

                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            int userId = Convert.ToInt32(r.GetValue(0));
                            string userEmail = r.GetString(1);
                            new HotelsWindow(ConnStr, userId, userEmail).Show();
                            Close();
                            return;
                        }
                    }
                }

                ErrorText.Text = "Неверный email или пароль.";
                PasswordBox.Clear();
                PasswordVisibleBox.Clear();
                PasswordBox.Focus();
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Ошибка подключения к БД.";
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }

        private void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            string firstName = RegFirstNameBox.Text.Trim();
            string lastName = RegLastNameBox.Text.Trim();
            string idnp = RegIdnpBox.Text.Trim();
            string email = RegEmailBox.Text.Trim();
            string phone = RegPhoneBox.Text.Trim();
            string pwd1 = _regPwd1Visible ? RegPasswordVisibleBox.Text : RegPasswordBox.Password;
            string pwd2 = _regPwd2Visible ? RegPasswordVisibleBox2.Text : RegPasswordBox2.Password;

            // Имя
            if (string.IsNullOrWhiteSpace(firstName))
            { RegErrorText.Text = "Введите имя."; return; }

            // Фамилия
            if (string.IsNullOrWhiteSpace(lastName))
            { RegErrorText.Text = "Введите фамилию."; return; }

            // ИДНП — ровно 14 цифр
            if (string.IsNullOrWhiteSpace(idnp) || idnp.Length != 14)
            { RegErrorText.Text = "ИДНП должен содержать ровно 14 цифр."; return; }

            // Email
            if (string.IsNullOrWhiteSpace(email) ||
                !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            { RegErrorText.Text = "Введите корректный email."; return; }

            // Телефон: от 7 до 16 символов
            if (string.IsNullOrWhiteSpace(phone) ||
                !Regex.IsMatch(phone, @"^\+?[\d\s\-\(\)]{7,16}$"))
            { RegErrorText.Text = "Телефон должен содержать от 7 до 16 цифр."; return; }

            // Пароль: ровно 8 символов
            if (string.IsNullOrWhiteSpace(pwd1) || pwd1.Length < 8)
            { RegErrorText.Text = "Пароль должен содержать 8 символов."; return; }

            if (pwd1 != pwd2)
            { RegErrorText.Text = "Пароли не совпадают."; return; }

            try
            {
                using (var conn = new MySqlConnection(ConnStr))
                {
                    conn.Open();

                    // Проверка: email уже зарегистрирован?
                    var checkCmd = new MySqlCommand(
                        "SELECT COUNT(*) FROM guest WHERE email = @e", conn);
                    checkCmd.Parameters.AddWithValue("@e", email);
                    int exists = Convert.ToInt32(checkCmd.ExecuteScalar());
                    if (exists > 0)
                    { RegErrorText.Text = "Этот email уже зарегистрирован."; return; }

                    // Проверка: ИДНП уже зарегистрирован?
                    var checkIdnp = new MySqlCommand(
                        "SELECT COUNT(*) FROM guest WHERE IDNP = @idnp", conn);
                    checkIdnp.Parameters.AddWithValue("@idnp", idnp);
                    int idnpExists = Convert.ToInt32(checkIdnp.ExecuteScalar());
                    if (idnpExists > 0)
                    { RegErrorText.Text = "Этот ИДНП уже зарегистрирован."; return; }

                    var guestCmd = new MySqlCommand(
                        @"INSERT INTO guest (first_name, last_name, IDNP, email, phone, pwd_hash)
                          VALUES (@fn, @ln, @idnp, @email, @phone, @p)", conn);
                    guestCmd.Parameters.AddWithValue("@fn", firstName);
                    guestCmd.Parameters.AddWithValue("@ln", lastName);
                    guestCmd.Parameters.AddWithValue("@idnp", idnp);
                    guestCmd.Parameters.AddWithValue("@email", email);
                    guestCmd.Parameters.AddWithValue("@phone", phone);
                    guestCmd.Parameters.AddWithValue("@p", pwd1);

                    guestCmd.ExecuteNonQuery();
                }

                MessageBox.Show(
                    $"Аккаунт успешно создан!\nТеперь вы можете войти.",
                    "Регистрация завершена",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                BtnGoLogin_Click(sender, e);
                LoginBox.Text = email;
            }
            catch (Exception ex)
            {
                RegErrorText.Text = "Ошибка регистрации: " + ex.Message;
            }
        }
    }
}