using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using System.IO;
using System.Windows;

namespace HotelBooking
{
    public partial class MyBookingsWindow : Window
    {
        private string _connectionString;
        private int _userId;

        public MyBookingsWindow(string connectionString, int userId)
        {
            InitializeComponent();
            _connectionString = connectionString;
            _userId = userId;
            Loaded += (s, e) => LoadBookings();
        }

        private void LoadBookings()
        {
            var list = new List<BookingRow>();

            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();
                    var cmd = new MySqlCommand(@"
                        SELECT h.nazvanie,
                               b.room_type,
                               DATE_FORMAT(b.check_in,  '%d-%m-%Y') AS check_in,
                               DATE_FORMAT(b.check_out, '%d-%m-%Y') AS check_out,
                               DATEDIFF(b.check_out, b.check_in)    AS nights,
                               b.summa,
                               h.hotel_id
                        FROM booking b
                        JOIN hotel h ON b.hotel_id = h.hotel_id
                        WHERE b.guest_id = @uid
                        ORDER BY b.check_in DESC", conn);

                    cmd.Parameters.AddWithValue("@uid", _userId);

                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int hotelId = Convert.ToInt32(r.GetValue(6));
                            string hotelName = r.GetString(0).Trim();

                            list.Add(new BookingRow
                            {
                                HotelName = hotelName,
                                RoomType = r.GetString(1),
                                CheckIn = r.GetString(2),
                                CheckOut = r.GetString(3),
                                Nights = r.GetInt32(4).ToString(),
                                Summa = r.GetDecimal(5).ToString("0.00$"),
                                ImagePath = FindHotelImage(hotelId, hotelName)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки броней:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            BookingsGrid.ItemsSource = list;

            if (list.Count == 0)
                MessageBox.Show("У вас пока нет броней.", "Мои брони",
                    MessageBoxButton.OK, MessageBoxImage.Information);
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

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    }

    public class BookingRow
    {
        public string HotelName { get; set; }
        public string RoomType { get; set; }
        public string CheckIn { get; set; }
        public string CheckOut { get; set; }
        public string Nights { get; set; }
        public string Summa { get; set; }
        public string ImagePath { get; set; }
    }
}