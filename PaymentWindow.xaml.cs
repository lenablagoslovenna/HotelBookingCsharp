using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace HotelBooking
{
    public partial class PaymentWindow : Window
    {
        private readonly decimal _totalAmount;
        private bool _isExpiryValid = false;

        public PaymentWindow(decimal totalAmount, string hotelName, string roomType)
        {
            InitializeComponent();
            _totalAmount = totalAmount;

            TxtTotalAmount.Text = totalAmount.ToString("0.00", CultureInfo.InvariantCulture) + " $";
            TxtOrderInfo.Text   = $"{hotelName}  •  {roomType}";
        }

        // ── Номер карты ──────────────────────────────────────────────────────

        private void CardNumber_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !char.IsDigit(e.Text, 0);
        }

        private void TxtCardNumber_TextChanged(object sender, TextChangedEventArgs e)
        {
            string raw = Regex.Replace(TxtCardNumber.Text, @"\D", "");
            if (raw.Length > 16) raw = raw.Substring(0, 16);

            // Форматирование: XXXX XXXX XXXX XXXX
            string formatted = "";
            for (int i = 0; i < raw.Length; i++)
            {
                if (i > 0 && i % 4 == 0) formatted += " ";
                formatted += raw[i];
            }

            // Устанавливаем текст без зацикливания события
            TxtCardNumber.TextChanged -= TxtCardNumber_TextChanged;
            TxtCardNumber.Text = formatted;
            TxtCardNumber.CaretIndex = formatted.Length;
            TxtCardNumber.TextChanged += TxtCardNumber_TextChanged;

            // Превью на карточке
            if (raw.Length == 0)
                TxtCardNumberPreview.Text = "•••• •••• •••• ••••";
            else
            {
                string preview = "";
                for (int i = 0; i < 16; i++)
                {
                    if (i > 0 && i % 4 == 0) preview += " ";
                    preview += i < raw.Length ? raw[i] : '•';
                }
                TxtCardNumberPreview.Text = preview;
            }

            // Определение типа карты по первой цифре
            UpdateCardTypeLabel(raw);
            ValidateAndTogglePayButton();
        }

        private void UpdateCardTypeLabel(string raw)
        {
            if (raw.Length == 0) { TxtCardTypeLabel.Text = "Debit Card"; return; }
            char first = raw[0];
            if (first == '4')      TxtCardTypeLabel.Text = "Visa";
            else if (first == '5') TxtCardTypeLabel.Text = "Mastercard";
            else if (first == '3') TxtCardTypeLabel.Text = "Amex";
            else if (first == '2') TxtCardTypeLabel.Text = "Mir";
            else                   TxtCardTypeLabel.Text = "Debit Card";
        }

        // ── Срок действия ────────────────────────────────────────────────────

        private void Expiry_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !char.IsDigit(e.Text, 0);
        }

        private void TxtExpiry_TextChanged(object sender, TextChangedEventArgs e)
        {
            TxtExpiry.TextChanged -= TxtExpiry_TextChanged;

            string raw = Regex.Replace(TxtExpiry.Text, @"\D", "");
            if (raw.Length > 4) raw = raw.Substring(0, 4);

            string formatted = raw.Length >= 2
                ? raw.Substring(0, 2) + "/" + raw.Substring(2)
                : raw;

            TxtExpiry.Text       = formatted;
            TxtExpiry.CaretIndex = formatted.Length;
            TxtExpiry.TextChanged += TxtExpiry_TextChanged;

            // Превью
            TxtCardExpPreview.Text = formatted.Length == 0 ? "MM/YY" : formatted;

            // Live-проверка просрочки (показываем предупреждение сразу)
            CheckExpiryValidity(raw);
            ValidateAndTogglePayButton();
        }

        /// <summary>
        /// Проверяет не просрочена ли карта. Предупреждение показывается сразу при вводе,
        /// не дожидаясь нажатия кнопки.
        /// </summary>
        private void CheckExpiryValidity(string raw)
        {
            // Показываем ошибку только когда введены все 4 цифры
            if (raw.Length < 4)
            {
                TxtExpiryError.Visibility = Visibility.Collapsed;
                TxtExpiry.Style = (Style)FindResource("InputBox");
                _isExpiryValid  = false;
                return;
            }

            if (!int.TryParse(raw.Substring(0, 2), out int month) ||
                !int.TryParse(raw.Substring(2, 2), out int year))
            {
                ShowExpiryError(true);
                return;
            }

            if (month < 1 || month > 12)
            {
                ShowExpiryError(true);
                return;
            }

            // Год двузначный → полный
            int fullYear = 2000 + year;
            var expiry   = new DateTime(fullYear, month, 1).AddMonths(1).AddDays(-1);

            if (expiry < DateTime.Today)
            {
                ShowExpiryError(true);
            }
            else
            {
                ShowExpiryError(false);
                _isExpiryValid = true;
            }
        }

        private void ShowExpiryError(bool show)
        {
            if (show)
            {
                TxtExpiryError.Visibility = Visibility.Visible;
                // Красная рамка на поле
                TxtExpiry.BorderBrush = new SolidColorBrush(Color.FromRgb(192, 57, 43));
                TxtExpiry.Background  = new SolidColorBrush(Color.FromRgb(255, 245, 245));
                _isExpiryValid        = false;
            }
            else
            {
                TxtExpiryError.Visibility = Visibility.Collapsed;
                TxtExpiry.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 216));
                TxtExpiry.Background  = Brushes.White;
            }
        }

        // ── CVV ─────────────────────────────────────────────────────────────

        private void PbCvv_PasswordChanged(object sender, RoutedEventArgs e)
        {
            ValidateAndTogglePayButton();
        }

        // ── Имя ─────────────────────────────────────────────────────────────

        private void CardName_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // Разрешаем только буквы и пробел
            e.Handled = !Regex.IsMatch(e.Text, @"^[a-zA-Zа-яА-ЯёЁ\s]+$");
        }

        private void TxtCardName_TextChanged(object sender, TextChangedEventArgs e)
        {
            string name = TxtCardName.Text.Trim().ToUpper();
            TxtCardNamePreview.Text = string.IsNullOrWhiteSpace(name) ? "ИМЯ ФАМИЛИЯ" : name;
            ValidateAndTogglePayButton();
        }

        // ── Активация кнопки ─────────────────────────────────────────────────

        private void ValidateAndTogglePayButton()
        {
            string rawNum  = Regex.Replace(TxtCardNumber.Text, @"\D", "");
            string rawExp  = Regex.Replace(TxtExpiry.Text, @"\D", "");
            string cvv     = PbCvv.Password;
            string name    = TxtCardName.Text.Trim();

            bool cardOk = rawNum.Length == 16;
            bool expOk  = rawExp.Length == 4 && _isExpiryValid;
            bool cvvOk  = cvv.Length >= 3 && cvv.Length <= 4;
            bool nameOk = name.Length >= 3;

            BtnConfirmPay.IsEnabled = cardOk && expOk && cvvOk && nameOk;
        }

        // ── Подтверждение оплаты ─────────────────────────────────────────────

        private void BtnConfirmPay_Click(object sender, RoutedEventArgs e)
        {
            // Финальная проверка (на случай ручного обхода)
            if (!_isExpiryValid)
            {
                MessageBox.Show("Срок действия карты истёк. Используйте другую карту.",
                    "Ошибка оплаты", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Имитация успешной оплаты
            BtnConfirmPay.IsEnabled = false;
            BtnConfirmPay.Content   = "Обработка...";

            // В реальном проекте здесь — вызов платёжного API
            // Для демо — сразу успех
            DialogResult = true;
        }
    }
}
