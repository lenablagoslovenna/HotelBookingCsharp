using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using System.IO;
using System.Windows;
using System.Windows.Input;

namespace HotelBooking
{
    public partial class HotelsWindow : Window
    {
        private string _connectionString;
        private int _userId;
        private string _username;

        private List<HotelCard> _allHotels = new List<HotelCard>();

        public HotelsWindow(string connectionString, int userId, string username)
        {
            InitializeComponent();
            _connectionString = connectionString;
            _userId = userId;
            _username = username;
            Loaded += HotelsWindow_Loaded;
        }

        private void HotelsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LoadHotels();
        }

        // ── Загрузка отелей ───────────────────────────────────────────────

        private void LoadHotels()
        {
            _allHotels.Clear();

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    var cmd = new MySqlCommand(
                        @"SELECT hotel_id, nazvanie, adres, rating,
                                 price_standard, price_lux, price_econom, price_family
                          FROM hotel ORDER BY hotel_id", conn);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int id = reader.GetInt16(0);
                            string name = reader.GetString(1).Trim();
                            string adres = reader.GetString(2).Trim();
                            decimal rating = reader.GetDecimal(3);
                            decimal pStd = reader.GetDecimal(4);
                            decimal pLux = reader.GetDecimal(5);
                            decimal pEco = reader.GetDecimal(6);
                            decimal pFam = reader.GetDecimal(7);

                            decimal minPrice = Math.Min(pStd, Math.Min(pLux, Math.Min(pEco, pFam)));
                            string imgPath = FindHotelImage(id, name);

                            _allHotels.Add(new HotelCard
                            {
                                HotelId = id,
                                Nazvanie = name,
                                Adres = adres,
                                Rating = rating.ToString("0.0"),
                                MinPriceText = $"От: {minPrice:0}$",
                                ImagePath = imgPath,
                                PriceStandard = pStd,
                                PriceLux = pLux,
                                PriceEconom = pEco,
                                PriceFamily = pFam
                            });
                        }
                    }
                }

                HotelsPanel.ItemsSource = _allHotels;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки отелей:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string FindHotelImage(int id, string name)
        {
            string[] exts = { ".jpg", ".jpeg", ".png" };
            string imgDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "img");

            foreach (var ext in exts)
            {
                string byId = Path.Combine(imgDir, $"{id}{ext}");
                if (File.Exists(byId)) return byId;

                string byName = Path.Combine(imgDir, $"{name.Trim()}{ext}");
                if (File.Exists(byName)) return byName;
            }

            string ph = Path.Combine(imgDir, "placeholder.png");
            return File.Exists(ph) ? ph : null;
        }

        // ── Клик по карточке отеля ────────────────────────────────────────

        private void HotelCard_Click(object sender, MouseButtonEventArgs e)
        {
            var element = sender as FrameworkElement;
            if (element?.DataContext is HotelCard card)
            {
                var dlg = new AddBookingWindow(_connectionString, _userId, card.HotelId)
                {
                    Owner = this
                };
                dlg.ShowDialog();
            }
        }

        // ── Поиск ─────────────────────────────────────────────────────────

        private void SearchBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            string q = SearchBox.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(q))
            {
                HotelsPanel.ItemsSource = _allHotels;
                return;
            }

            var filtered = new List<HotelCard>();
            foreach (var h in _allHotels)
            {
                if (h.Nazvanie.ToLower().Contains(q) || h.Adres.ToLower().Contains(q))
                    filtered.Add(h);
            }
            HotelsPanel.ItemsSource = filtered;
        }

        // ── Аватар / выход ────────────────────────────────────────────────

        private void AvatarBtn_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            AvatarPopup.IsOpen = !AvatarPopup.IsOpen;
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            AvatarPopup.IsOpen = false;

            var result = MessageBox.Show(
                "Вы уверены, что хотите выйти из аккаунта?",
                "Выход", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                new LoginWindow().Show();
                Close();
            }
        }

        // ── Мои брони ─────────────────────────────────────────────────────

        private void BtnMyBookings_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new MyBookingsWindow(_connectionString, _userId) { Owner = this };
            dlg.ShowDialog();
        }
    }

    // ── Модель карточки отеля ─────────────────────────────────────────────

    public class HotelCard
    {
        public int HotelId { get; set; }
        public string Nazvanie { get; set; }
        public string Adres { get; set; }
        public string Rating { get; set; }
        public string MinPriceText { get; set; }
        public string ImagePath { get; set; }

        // Цены — нужны для передачи в AddBookingWindow (userMode)
        public decimal PriceStandard { get; set; }
        public decimal PriceLux { get; set; }
        public decimal PriceEconom { get; set; }
        public decimal PriceFamily { get; set; }
    }
}