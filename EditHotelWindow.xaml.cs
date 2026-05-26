using System;
using MySql.Data.MySqlClient;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace HotelBooking
{
    public partial class EditHotelWindow : Window
    {
        private readonly string _conn;
        private readonly int _hotelId;
        private string _selectedPhotoPath = null;
        private string _existingPhotoFileName = null;

        public EditHotelWindow(string connectionString, int hotelId)
        {
            InitializeComponent();
            _conn = connectionString;
            _hotelId = hotelId;
            LoadHotel();
        }

        // ── Загрузка данных отеля ────────────────────────────────────────────

        private void LoadHotel()
        {
            try
            {
                using (var conn = new MySqlConnection(_conn))
                {
                    conn.Open();
                    var cmd = new MySqlCommand(
                        "SELECT nazvanie, adres, rating, price_standard, price_lux, price_econom, price_family FROM hotel WHERE hotel_id = @id",
                        conn);
                    cmd.Parameters.AddWithValue("@id", _hotelId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            TxtName.Text = r["nazvanie"].ToString();
                            TxtAddress.Text = r["adres"].ToString();

                            if (r["rating"] != DBNull.Value)
                            {
                                decimal rating = Convert.ToDecimal(r["rating"]);
                                TxtRating.Text = rating.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                            }

                            TxtPriceStandard.Text = Convert.ToDecimal(r["price_standard"]).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                            TxtPriceLux.Text = Convert.ToDecimal(r["price_lux"]).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                            TxtPriceEconom.Text = Convert.ToDecimal(r["price_econom"]).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                            TxtPriceFamily.Text = Convert.ToDecimal(r["price_family"]).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки данных отеля:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TryLoadPreview(string fileName)
        {
            string imgFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "img");
            string fullPath = Path.Combine(imgFolder, fileName);
            if (File.Exists(fullPath))
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(fullPath);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    ImgPreview.Source = bmp;
                    PhotoPreviewBorder.Visibility = Visibility.Visible;
                }
                catch { PhotoPreviewBorder.Visibility = Visibility.Collapsed; }
            }
        }

        // ── Выбор нового фото ────────────────────────────────────────────────

        private void BtnBrowsePhoto_Click(object sender, RoutedEventArgs e)
        {
            string imgFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "img");
            if (!Directory.Exists(imgFolder))
                Directory.CreateDirectory(imgFolder);

            var dlg = new OpenFileDialog
            {
                Title = "Выберите фото отеля",
                InitialDirectory = imgFolder,
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.webp",
                Multiselect = false
            };

            if (dlg.ShowDialog() == true)
            {
                _selectedPhotoPath = dlg.FileName;
                TxtPhotoPath.Text = Path.GetFileName(_selectedPhotoPath);

                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(_selectedPhotoPath);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    ImgPreview.Source = bmp;
                    PhotoPreviewBorder.Visibility = Visibility.Visible;
                }
                catch { PhotoPreviewBorder.Visibility = Visibility.Collapsed; }
            }
        }

        // ── Валидация рейтинга ───────────────────────────────────────────────

        private void Rating_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            string current = TxtRating.Text;
            string incoming = e.Text;

            if (!Regex.IsMatch(incoming, @"^[\d.]$")) { e.Handled = true; return; }
            if (incoming == "." && current.Contains(".")) { e.Handled = true; return; }
            if (!current.Contains(".") && incoming != ".")
            {
                if (int.TryParse(incoming, out int digit) && digit > 5) { e.Handled = true; return; }
            }
            if (current.Contains("."))
            {
                int dotIndex = current.IndexOf('.');
                string afterDot = current.Substring(dotIndex + 1);
                if (afterDot.Length >= 1) { e.Handled = true; return; }
            }
        }

        private void Rating_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            string text = TxtRating.Text;
            string clean = "";
            bool hasDot = false;
            foreach (char c in text)
            {
                if (char.IsDigit(c))
                {
                    if (!hasDot && clean.Length == 0) { if (int.Parse(c.ToString()) <= 5) clean += c; }
                    else if (hasDot) { string afterDot = clean.Substring(clean.IndexOf('.') + 1); if (afterDot.Length == 0) clean += c; }
                }
                else if (c == '.' && !hasDot && clean.Length > 0) { clean += c; hasDot = true; }
            }
            if (clean != text)
            {
                int caret = TxtRating.CaretIndex;
                TxtRating.Text = clean;
                TxtRating.CaretIndex = Math.Min(caret, clean.Length);
            }
        }

        // ── Валидация цен ────────────────────────────────────────────────────

        private void Price_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            var tb = sender as System.Windows.Controls.TextBox;
            string current = tb?.Text ?? "";
            string incoming = e.Text;

            if (!Regex.IsMatch(incoming, @"^[\d.]$")) { e.Handled = true; return; }
            if (incoming == "." && current.Contains(".")) { e.Handled = true; return; }

            if (current.Contains("."))
            {
                int dotIndex = current.IndexOf('.');
                string afterDot = current.Substring(dotIndex + 1);
                if (afterDot.Length >= 2 && incoming != ".") { e.Handled = true; return; }
            }
        }

        // ── Сохранение ───────────────────────────────────────────────────────

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            string name = TxtName.Text.Trim();
            string address = TxtAddress.Text.Trim();
            string ratingStr = TxtRating.Text.Trim();

            if (string.IsNullOrEmpty(name))
            { MessageBox.Show("Введите название отеля.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (string.IsNullOrEmpty(address))
            { MessageBox.Show("Введите адрес отеля.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (!Regex.IsMatch(ratingStr, @"^[0-5]\.[0-9]$"))
            {
                MessageBox.Show("Рейтинг должен быть в формате X.Y, где X от 0 до 5, Y от 0 до 9.\nПример: 4.6",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TryParsePrice(TxtPriceStandard.Text, out decimal priceStandard))
            { MessageBox.Show("Введите корректную цену для номера «Стандарт».", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (!TryParsePrice(TxtPriceLux.Text, out decimal priceLux))
            { MessageBox.Show("Введите корректную цену для номера «Люкс».", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (!TryParsePrice(TxtPriceEconom.Text, out decimal priceEconom))
            { MessageBox.Show("Введите корректную цену для номера «Эконом».", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (!TryParsePrice(TxtPriceFamily.Text, out decimal priceFamily))
            { MessageBox.Show("Введите корректную цену для номера «Семейный».", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            decimal rating = decimal.Parse(ratingStr, System.Globalization.CultureInfo.InvariantCulture);

            string photoFileName = _existingPhotoFileName;
            if (!string.IsNullOrEmpty(_selectedPhotoPath))
            {
                string imgFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "img");
                if (!_selectedPhotoPath.StartsWith(imgFolder, StringComparison.OrdinalIgnoreCase))
                {
                    string destPath = Path.Combine(imgFolder, Path.GetFileName(_selectedPhotoPath));
                    try { File.Copy(_selectedPhotoPath, destPath, overwrite: true); } catch { }
                }
                photoFileName = Path.GetFileName(_selectedPhotoPath);
            }

            try
            {
                using (var conn = new MySqlConnection(_conn))
                {
                    conn.Open();
                    var cmd = new MySqlCommand(
                        @"UPDATE hotel SET
                            nazvanie       = @name,
                            adres          = @address,
                            rating         = @rating,
                            price_standard = @ps,
                            price_lux      = @pl,
                            price_econom   = @pe,
                            price_family   = @pf
                          WHERE hotel_id = @id",
                        conn);
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.Parameters.AddWithValue("@address", address);
                    cmd.Parameters.AddWithValue("@rating", rating);
                    cmd.Parameters.AddWithValue("@ps", priceStandard);
                    cmd.Parameters.AddWithValue("@pl", priceLux);
                    cmd.Parameters.AddWithValue("@pe", priceEconom);
                    cmd.Parameters.AddWithValue("@pf", priceFamily);
                    cmd.Parameters.AddWithValue("@id", _hotelId);
                    cmd.ExecuteNonQuery();
                }
                MessageBox.Show("Данные отеля успешно обновлены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool TryParsePrice(string text, out decimal value)
        {
            return decimal.TryParse(
                text.Replace(",", "."),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture,
                out value) && value >= 0;
        }
    }
}