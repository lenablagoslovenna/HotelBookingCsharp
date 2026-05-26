using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HotelBooking
{
    public partial class EditBookingWindow : Window
    {
        private readonly string _conn;
        private readonly int _bookingId;
        private DateTime _bookingDate;

        private List<(int Id, string Display)> _guests = new List<(int, string)>();

        // Храним Id, имя и все цены отеля
        private List<(int Id, string Name, decimal PriceStandard, decimal PriceLux, decimal PriceEconom, decimal PriceFamily)>
            _hotels = new List<(int, string, decimal, decimal, decimal, decimal)>();

        private List<(DateTime From, DateTime To)> _bookedRanges = new List<(DateTime, DateTime)>();

        // Флаг: при первоначальной загрузке не сбрасывать даты и не пересчитывать до конца загрузки
        private bool _initializing = true;

        public EditBookingWindow(string connectionString, int bookingId)
        {
            InitializeComponent();
            _conn = connectionString;
            _bookingId = bookingId;
            LoadGuests();
            LoadHotels();
            LoadBooking();
        }

        // ── Загрузка справочников ────────────────────────────────────────────

        private void LoadGuests()
        {
            _guests.Clear();
            CmbGuest.Items.Clear();
            using (var conn = new MySqlConnection(_conn))
            {
                conn.Open();
                var cmd = new MySqlCommand(
                    "SELECT guest_id, first_name, last_name, IDNP FROM guest ORDER BY first_name, last_name",
                    conn);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        int id = Convert.ToInt32(r["guest_id"]);
                        string display = $"{r["first_name"]} {r["last_name"]} ({r["IDNP"]})";
                        _guests.Add((id, display));
                        CmbGuest.Items.Add(display);
                    }
                }
            }
        }

        private void LoadHotels()
        {
            _hotels.Clear();
            CmbHotel.Items.Clear();
            using (var conn = new MySqlConnection(_conn))
            {
                conn.Open();
                var cmd = new MySqlCommand(
                    "SELECT hotel_id, nazvanie, price_standard, price_lux, price_econom, price_family FROM hotel ORDER BY nazvanie",
                    conn);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        int id = Convert.ToInt32(r["hotel_id"]);
                        string name = r["nazvanie"].ToString();
                        decimal ps = Convert.ToDecimal(r["price_standard"]);
                        decimal pl = Convert.ToDecimal(r["price_lux"]);
                        decimal pe = Convert.ToDecimal(r["price_econom"]);
                        decimal pf = Convert.ToDecimal(r["price_family"]);
                        _hotels.Add((id, name, ps, pl, pe, pf));
                        CmbHotel.Items.Add(name);
                    }
                }
            }
        }

        // ── Загрузка текущей брони ───────────────────────────────────────────

        private void LoadBooking()
        {
            try
            {
                using (var conn = new MySqlConnection(_conn))
                {
                    conn.Open();
                    var cmd = new MySqlCommand(
                        "SELECT guest_id, hotel_id, adults, children, room_type, " +
                        "       check_in, check_out, booking_date, summa " +
                        "FROM booking WHERE booking_id = @id",
                        conn);
                    cmd.Parameters.AddWithValue("@id", _bookingId);

                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) return;

                        int gid = Convert.ToInt32(r["guest_id"]);
                        int hid = Convert.ToInt32(r["hotel_id"]);

                        for (int i = 0; i < _guests.Count; i++)
                            if (_guests[i].Id == gid) { CmbGuest.SelectedIndex = i; break; }

                        // Подписываемся на смену отеля/типа ДО установки значений,
                        // но _initializing = true — даты не сбросятся
                        CmbHotel.SelectionChanged += CmbHotel_SelectionChanged;
                        CmbRoomType.SelectionChanged += CmbRoomType_SelectionChanged;

                        for (int i = 0; i < _hotels.Count; i++)
                            if (_hotels[i].Id == hid) { CmbHotel.SelectedIndex = i; break; }

                        string rt = r["room_type"].ToString();
                        foreach (ComboBoxItem item in CmbRoomType.Items)
                            if (item.Content.ToString() == rt) { CmbRoomType.SelectedItem = item; break; }

                        TxtAdults.Text = r["adults"].ToString();
                        TxtChildren.Text = r["children"].ToString();

                        DateTime checkIn = Convert.ToDateTime(r["check_in"]);
                        DateTime checkOut = Convert.ToDateTime(r["check_out"]);

                        ApplyBlackoutDates();

                        // Не ограничиваем DisplayDateStart сегодняшней датой —
                        // при редактировании можно выбрать любую дату (в т.ч. прошлую)
                        DpCheckIn.DisplayDateStart = null;
                        DpCheckOut.DisplayDateStart = checkIn.AddDays(1);
                        DpCheckIn.DisplayDateEnd = null;
                        DpCheckIn.SelectedDate = checkIn;
                        DpCheckOut.SelectedDate = checkOut;

                        TxtBookingDate.Text = Convert.ToDateTime(r["booking_date"]).ToString("dd-MM-yyyy");
                        _bookingDate = Convert.ToDateTime(r["booking_date"]);

                        // Снимаем флаг инициализации и подключаем обработчики дат
                        _initializing = false;
                        DpCheckIn.SelectedDateChanged += DpCheckIn_SelectedDateChanged;
                        DpCheckOut.SelectedDateChanged += DpCheckOut_SelectedDateChanged;

                        // Обновляем подсказку цен и пересчитываем сумму
                        UpdatePriceHint();
                        RecalcSumma();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки брони:\n" + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Загрузка занятых дат из БД ───────────────────────────────────────

        private void RefreshBookedDates()
        {
            _bookedRanges.Clear();

            if (CmbHotel.SelectedIndex < 0 || CmbRoomType.SelectedIndex < 0)
            {
                ApplyBlackoutDates();
                return;
            }

            int hotelId = _hotels[CmbHotel.SelectedIndex].Id;
            string roomType = ((ComboBoxItem)CmbRoomType.SelectedItem).Content.ToString();

            try
            {
                using (var conn = new MySqlConnection(_conn))
                {
                    conn.Open();
                    var cmd = new MySqlCommand("sp_GetBookedDates", conn)
                    {
                        CommandType = System.Data.CommandType.StoredProcedure
                    };
                    cmd.Parameters.AddWithValue("@p_hotel_id", hotelId);
                    cmd.Parameters.AddWithValue("@p_room_type", roomType);
                    cmd.Parameters.AddWithValue("@p_exclude_booking_id", _bookingId);

                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            _bookedRanges.Add((Convert.ToDateTime(r["BlockedFrom"]),
                                               Convert.ToDateTime(r["BlockedTo"])));
                        }
                    }
                }

                ApplyBlackoutDates();

                // При смене отеля/типа номера (не при инициализации) — сбрасываем даты
                if (!_initializing)
                {
                    DpCheckIn.SelectedDate = null;
                    DpCheckOut.SelectedDate = null;
                    DpCheckIn.DisplayDateStart = null;
                    DpCheckOut.DisplayDateStart = null;
                    DpCheckIn.DisplayDateEnd = null;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки занятых дат:\n" + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }

            UpdatePriceHint();
            RecalcSumma();
        }

        private void ApplyBlackoutDates()
        {
            DpCheckIn.BlackoutDates.Clear();
            DpCheckOut.BlackoutDates.Clear();

            foreach (var (from, to) in _bookedRanges)
            {
                DateTime ciEnd = to.AddDays(-1);
                if (from <= ciEnd) try { DpCheckIn.BlackoutDates.Add(new CalendarDateRange(from, ciEnd)); } catch { }

                DateTime coStart = from.AddDays(1);
                if (coStart <= to) try { DpCheckOut.BlackoutDates.Add(new CalendarDateRange(coStart, to)); } catch { }
            }
        }

        // ── Пересчёт суммы ───────────────────────────────────────────────────

        private decimal GetNightlyRate()
        {
            if (CmbHotel.SelectedIndex < 0 || CmbRoomType.SelectedIndex < 0)
                return 0m;

            var h = _hotels[CmbHotel.SelectedIndex];
            string rt = ((ComboBoxItem)CmbRoomType.SelectedItem).Content.ToString();

            switch (rt)
            {
                case "Стандарт": return h.PriceStandard;
                case "Люкс": return h.PriceLux;
                case "Эконом": return h.PriceEconom;
                case "Семейный": return h.PriceFamily;
                default: return 0m;
            }
        }

        private void RecalcSumma()
        {
            if (_initializing) return;

            decimal rate = GetNightlyRate();

            if (rate == 0 || !DpCheckIn.SelectedDate.HasValue || !DpCheckOut.SelectedDate.HasValue)
            {
                TxtSumma.Text = "0.00";
                TxtSummaBreakdown.Text = "";
                return;
            }

            int nights = (DpCheckOut.SelectedDate.Value - DpCheckIn.SelectedDate.Value).Days;
            if (nights <= 0) { TxtSumma.Text = "0.00"; TxtSummaBreakdown.Text = ""; return; }

            int adults = int.TryParse(TxtAdults.Text, out int a) ? a : 0;
            int children = int.TryParse(TxtChildren.Text, out int c) ? c : 0;

            decimal summa = (adults * rate + children * rate * 0.5m) * nights;
            TxtSumma.Text = summa.ToString("0.00", CultureInfo.InvariantCulture);

            TxtSummaBreakdown.Text =
                $"{adults} взр. × {rate:0.00}$ + {children} дет. × {rate * 0.5m:0.00}$ = {adults * rate + children * rate * 0.5m:0.00}$ /ночь × {nights} ноч.";
        }

        private void UpdatePriceHint()
        {
            if (CmbHotel.SelectedIndex < 0)
            {
                PriceHintBorder.Visibility = Visibility.Collapsed;
                return;
            }
            var h = _hotels[CmbHotel.SelectedIndex];
            TxtPriceHint.Text =
                $"Цены за ночь (1 взр.):  Стандарт {h.PriceStandard:0.00}$  •  Люкс {h.PriceLux:0.00}$  •  Эконом {h.PriceEconom:0.00}$  •  Семейный {h.PriceFamily:0.00}$\n" +
                $"Дети считаются как 50% от цены взрослого.";
            PriceHintBorder.Visibility = Visibility.Visible;
        }

        // ── Обработчики смены отеля / типа номера ────────────────────────────

        private void CmbHotel_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshBookedDates();
        }

        private void CmbRoomType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshBookedDates();
        }

        // ── Синхронизация дат ────────────────────────────────────────────────

        private void DpCheckIn_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DpCheckIn.SelectedDate.HasValue)
            {
                DpCheckOut.DisplayDateStart = DpCheckIn.SelectedDate.Value.AddDays(1);
                if (DpCheckOut.SelectedDate.HasValue && DpCheckOut.SelectedDate.Value <= DpCheckIn.SelectedDate.Value)
                    DpCheckOut.SelectedDate = null;
            }
            else
            {
                DpCheckOut.DisplayDateStart = null;
            }
            RecalcSumma();
        }

        private void DpCheckOut_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DpCheckOut.SelectedDate.HasValue)
            {
                DpCheckIn.DisplayDateEnd = DpCheckOut.SelectedDate.Value.AddDays(-1);
                if (DpCheckIn.SelectedDate.HasValue && DpCheckIn.SelectedDate.Value >= DpCheckOut.SelectedDate.Value)
                    DpCheckIn.SelectedDate = null;
            }
            else
            {
                DpCheckIn.DisplayDateEnd = null;
            }
            RecalcSumma();
        }

        private void Guests_TextChanged(object sender, TextChangedEventArgs e)
        {
            RecalcSumma();
        }

        // ── Spinner helpers ──────────────────────────────────────────────────

        private void AdultsUp_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(TxtAdults.Text, out int v)) TxtAdults.Text = (v + 1).ToString();
        }

        private void AdultsDown_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(TxtAdults.Text, out int v) && v > 1) TxtAdults.Text = (v - 1).ToString();
        }

        private void ChildrenUp_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(TxtChildren.Text, out int v)) TxtChildren.Text = (v + 1).ToString();
        }

        private void ChildrenDown_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(TxtChildren.Text, out int v) && v > 0) TxtChildren.Text = (v - 1).ToString();
        }

        // ── Валидация ввода ──────────────────────────────────────────────────

        private void DigitsOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"^\d+$");
        }

        private bool DateRangeConflicts(DateTime checkIn, DateTime checkOut)
        {
            foreach (var (from, to) in _bookedRanges)
                if (checkIn < to && checkOut > from) return true;
            return false;
        }

        // ── Сохранение ───────────────────────────────────────────────────────

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (CmbGuest.SelectedIndex < 0)
            { MessageBox.Show("Выберите гостя.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (CmbHotel.SelectedIndex < 0)
            { MessageBox.Show("Выберите отель.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (CmbRoomType.SelectedIndex < 0)
            { MessageBox.Show("Выберите тип номера.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (!int.TryParse(TxtAdults.Text, out int adults) || adults < 1)
            { MessageBox.Show("Введите корректное количество взрослых.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (!int.TryParse(TxtChildren.Text, out int children) || children < 0)
            { MessageBox.Show("Введите корректное количество детей.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (DpCheckIn.SelectedDate == null)
            { MessageBox.Show("Выберите дату въезда.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            DateTime checkIn = DpCheckIn.SelectedDate.Value;

            if (DpCheckOut.SelectedDate == null)
            { MessageBox.Show("Выберите дату выезда.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            DateTime checkOut = DpCheckOut.SelectedDate.Value;
            if (checkOut <= checkIn)
            { MessageBox.Show("Дата выезда должна быть позже даты въезда.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (DateRangeConflicts(checkIn, checkOut))
            {
                MessageBox.Show("Выбранный период пересекается с существующей бронью.\nПожалуйста, выберите другие даты.",
                    "Конфликт дат", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Финальный пересчёт перед сохранением
            RecalcSumma();

            if (!decimal.TryParse(TxtSumma.Text.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal summa) || summa < 0)
            { MessageBox.Show("Не удалось рассчитать сумму. Проверьте данные.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            int guestId = _guests[CmbGuest.SelectedIndex].Id;
            int hotelId = _hotels[CmbHotel.SelectedIndex].Id;
            string roomType = ((ComboBoxItem)CmbRoomType.SelectedItem).Content.ToString();

            try
            {
                using (var conn = new MySqlConnection(_conn))
                {
                    conn.Open();
                    var cmd = new MySqlCommand(@"
                        UPDATE booking SET
                            guest_id  = @gid,
                            hotel_id  = @hid,
                            adults    = @adults,
                            children  = @children,
                            room_type = @rtype,
                            check_in  = @cin,
                            check_out = @cout,
                            summa     = @summa
                        WHERE booking_id = @id",
                        conn);
                    cmd.Parameters.AddWithValue("@gid", guestId);
                    cmd.Parameters.AddWithValue("@hid", hotelId);
                    cmd.Parameters.AddWithValue("@adults", adults);
                    cmd.Parameters.AddWithValue("@children", children);
                    cmd.Parameters.AddWithValue("@rtype", roomType);
                    cmd.Parameters.AddWithValue("@cin", checkIn);
                    cmd.Parameters.AddWithValue("@cout", checkOut);
                    cmd.Parameters.AddWithValue("@summa", summa);
                    cmd.Parameters.AddWithValue("@id", _bookingId);
                    cmd.ExecuteNonQuery();
                }
                MessageBox.Show("Бронь успешно обновлена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении:\n" + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}