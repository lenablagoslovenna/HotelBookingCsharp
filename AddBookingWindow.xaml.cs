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
    public partial class AddBookingWindow : Window
    {
        private readonly string _conn;
        private List<(int Id, string Display)> _guests = new List<(int, string)>();

        private List<(int Id, string Name, decimal PriceStandard, decimal PriceLux, decimal PriceEconom, decimal PriceFamily)>
            _hotels = new List<(int, string, decimal, decimal, decimal, decimal)>();

        private List<(DateTime From, DateTime To)> _bookedRanges = new List<(DateTime, DateTime)>();

        // ── Режим пользователя ───────────────────────────────────────────────
        // Если _isUserMode == true, блок гостя скрыт, отель зафиксирован,
        // кнопка "Сохранить" заменена на "Оплатить".
        private readonly bool _isUserMode;
        private readonly int _userId;
        private readonly int _preselectedHotelId;   // только для userMode

        /// <summary>Конструктор для администратора (поведение как раньше).</summary>
        public AddBookingWindow(string connectionString)
            : this(connectionString, isUserMode: false, userId: 0, preselectedHotelId: 0) { }

        /// <summary>Конструктор для пользователя — скрывает гостя, фиксирует отель, меняет кнопку.</summary>
        public AddBookingWindow(string connectionString, int userId, int preselectedHotelId)
            : this(connectionString, isUserMode: true, userId: userId, preselectedHotelId: preselectedHotelId) { }

        private AddBookingWindow(string connectionString, bool isUserMode, int userId, int preselectedHotelId)
        {
            InitializeComponent();
            _conn = connectionString;
            _isUserMode = isUserMode;
            _userId = userId;
            _preselectedHotelId = preselectedHotelId;

            TxtBookingDate.Text = DateTime.Today.ToString("dd-MM-yyyy");

            DpCheckIn.DisplayDateStart = DateTime.Today;
            DpCheckOut.DisplayDateStart = DateTime.Today.AddDays(1);

            DpCheckIn.SelectedDateChanged += DpCheckIn_SelectedDateChanged;
            DpCheckOut.SelectedDateChanged += DpCheckOut_SelectedDateChanged;

            if (_isUserMode)
                ApplyUserMode();

            LoadGuests();
            LoadHotels();

            if (CmbRoomType.Items.Count > 0)
                CmbRoomType.SelectedIndex = 0;
        }

        // ── Режим пользователя: скрываем/меняем UI ──────────────────────────

        private void ApplyUserMode()
        {
            // Скрываем блок выбора гостя
            GuestRow.Visibility = Visibility.Collapsed;

            // Замораживаем ComboBox отеля (не дадим менять)
            CmbHotel.IsEnabled = false;

            // Меняем кнопку
            BtnSave.Content = "💳  Оплатить";

            // Меняем заголовок окна
            Title = "Бронирование номера";
            TxtWindowTitle.Text = "Бронирование";
        }

        // ── Загрузка справочников ────────────────────────────────────────────

        private void LoadGuests()
        {
            if (_isUserMode) return;   // в пользовательском режиме гости не нужны

            _guests.Clear();
            try
            {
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
                        }
                    }
                }
                FilterGuests("");
                if (CmbGuest.Items.Count > 0) CmbGuest.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки гостей:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadHotels()
        {
            _hotels.Clear();
            CmbHotel.Items.Clear();
            try
            {
                using (var conn = new MySqlConnection(_conn))
                {
                    conn.Open();
                    var cmd = new MySqlCommand(
                        @"SELECT hotel_id, nazvanie, price_standard, price_lux, price_econom, price_family
                          FROM hotel ORDER BY nazvanie", conn);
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

                if (_isUserMode)
                {
                    // Выбираем нужный отель и блокируем список
                    int idx = _hotels.FindIndex(h => h.Id == _preselectedHotelId);
                    CmbHotel.SelectedIndex = idx >= 0 ? idx : 0;
                }
                else
                {
                    if (CmbHotel.Items.Count > 0) CmbHotel.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки отелей:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FilterGuests(string filter)
        {
            string savedText = CmbGuest.Text;
            CmbGuest.Items.Clear();
            foreach (var g in _guests)
            {
                if (string.IsNullOrEmpty(filter) ||
                    g.Display.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                    CmbGuest.Items.Add(g.Display);
            }
            CmbGuest.Text = savedText;
        }

        private void CmbGuest_PreviewKeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Down || e.Key == Key.Up || e.Key == Key.Enter) return;
            string typed = CmbGuest.Text;
            FilterGuests(typed);
            CmbGuest.Text = typed;
            CmbGuest.IsDropDownOpen = true;
            var tb = CmbGuest.Template?.FindName("PART_EditableTextBox", CmbGuest) as TextBox;
            tb?.Select(typed.Length, 0);
        }

        private void CmbGuest_DropDownOpened(object sender, EventArgs e)
        {
            FilterGuests(CmbGuest.Text);
        }

        // ── Занятые даты ─────────────────────────────────────────────────────

        private void RefreshBookedDates()
        {
            _bookedRanges.Clear();
            DpCheckIn.SelectedDate = null;
            DpCheckOut.SelectedDate = null;
            DpCheckOut.DisplayDateStart = DateTime.Today.AddDays(1);
            DpCheckIn.DisplayDateEnd = null;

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
                    cmd.Parameters.AddWithValue("@p_exclude_booking_id", DBNull.Value);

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
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки занятых дат:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            UpdatePriceHint();
            RecalcSumma();
        }

        private void ApplyBlackoutDates()
        {
            DpCheckIn.BlackoutDates.Clear();
            DpCheckOut.BlackoutDates.Clear();

            try { DpCheckIn.BlackoutDates.Add(new CalendarDateRange(DateTime.MinValue, DateTime.Today.AddDays(-1))); } catch { }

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
            if (CmbHotel.SelectedIndex < 0 || CmbRoomType.SelectedIndex < 0) return 0m;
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
            if (TxtSumma == null || TxtSummaBreakdown == null) return;

            decimal rate = GetNightlyRate();
            if (rate == 0 || !DpCheckIn.SelectedDate.HasValue || !DpCheckOut.SelectedDate.HasValue)
            {
                TxtSumma.Text = "0.00"; TxtSummaBreakdown.Text = ""; return;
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
            if (CmbHotel.SelectedIndex < 0) { PriceHintBorder.Visibility = Visibility.Collapsed; return; }
            var h = _hotels[CmbHotel.SelectedIndex];
            TxtPriceHint.Text =
                $"Цены за ночь (1 взр.):  Стандарт {h.PriceStandard:0.00}$  •  Люкс {h.PriceLux:0.00}$  •  Эконом {h.PriceEconom:0.00}$  •  Семейный {h.PriceFamily:0.00}$\n" +
                $"Дети считаются как 50% от цены взрослого.";
            PriceHintBorder.Visibility = Visibility.Visible;
        }

        // ── Обработчики ──────────────────────────────────────────────────────

        private void CmbHotel_SelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshBookedDates();
        private void CmbRoomType_SelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshBookedDates();

        private void DpCheckIn_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DpCheckIn.SelectedDate.HasValue)
            {
                DpCheckOut.DisplayDateStart = DpCheckIn.SelectedDate.Value.AddDays(1);
                if (DpCheckOut.SelectedDate.HasValue && DpCheckOut.SelectedDate.Value <= DpCheckIn.SelectedDate.Value)
                    DpCheckOut.SelectedDate = null;
            }
            else DpCheckOut.DisplayDateStart = DateTime.Today.AddDays(1);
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
            else DpCheckIn.DisplayDateEnd = null;
            RecalcSumma();
        }

        private void Guests_TextChanged(object sender, TextChangedEventArgs e) => RecalcSumma();

        private void AdultsUp_Click(object sender, RoutedEventArgs e)
        { if (int.TryParse(TxtAdults.Text, out int v)) TxtAdults.Text = (v + 1).ToString(); }

        private void AdultsDown_Click(object sender, RoutedEventArgs e)
        { if (int.TryParse(TxtAdults.Text, out int v) && v > 1) TxtAdults.Text = (v - 1).ToString(); }

        private void ChildrenUp_Click(object sender, RoutedEventArgs e)
        { if (int.TryParse(TxtChildren.Text, out int v)) TxtChildren.Text = (v + 1).ToString(); }

        private void ChildrenDown_Click(object sender, RoutedEventArgs e)
        { if (int.TryParse(TxtChildren.Text, out int v) && v > 0) TxtChildren.Text = (v - 1).ToString(); }

        private void DigitsOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        { e.Handled = !Regex.IsMatch(e.Text, @"^\d+$"); }

        private bool DateRangeConflicts(DateTime checkIn, DateTime checkOut)
        {
            foreach (var (from, to) in _bookedRanges)
                if (checkIn < to && checkOut > from) return true;
            return false;
        }

        // ── Кнопка Сохранить / Оплатить ──────────────────────────────────────

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // --- Общая валидация ---
            if (!_isUserMode && CmbGuest.SelectedIndex < 0)
            { MessageBox.Show("Выберите гостя.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (CmbHotel.SelectedIndex < 0)
            { MessageBox.Show("Выберите отель.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (CmbRoomType.SelectedIndex < 0)
            { MessageBox.Show("Выберите тип номера.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (!int.TryParse(TxtAdults.Text, out int adults) || adults < 1)
            { MessageBox.Show("Введите корректное количество взрослых (минимум 1).", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (!int.TryParse(TxtChildren.Text, out int children) || children < 0)
            { MessageBox.Show("Введите корректное количество детей.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (DpCheckIn.SelectedDate == null)
            { MessageBox.Show("Выберите дату въезда.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            DateTime checkIn = DpCheckIn.SelectedDate.Value;
            if (checkIn < DateTime.Today)
            { MessageBox.Show("Дата въезда не может быть раньше сегодняшней даты.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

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

            RecalcSumma();
            if (!decimal.TryParse(TxtSumma.Text.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal summa) || summa < 0)
            { MessageBox.Show("Не удалось рассчитать сумму. Проверьте данные.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            int hotelId = _hotels[CmbHotel.SelectedIndex].Id;
            string roomType = ((ComboBoxItem)CmbRoomType.SelectedItem).Content.ToString();

            if (_isUserMode)
            {
                // --- Пользовательский режим: сначала оплата ---
                var payWin = new PaymentWindow(summa, _hotels[CmbHotel.SelectedIndex].Name, roomType)
                {
                    Owner = this
                };
                bool? paid = payWin.ShowDialog();
                if (paid != true) return;   // пользователь закрыл окно оплаты

                SaveBooking(guestId: _userId, hotelId, adults, children, roomType, checkIn, checkOut, summa);
            }
            else
            {
                // --- Режим администратора: сразу сохраняем ---
                var foundGuest = _guests.Find(g => g.Display == CmbGuest.Text);
                if (foundGuest.Id == 0)
                { MessageBox.Show("Выберите гостя из списка.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

                SaveBooking(guestId: foundGuest.Id, hotelId, adults, children, roomType, checkIn, checkOut, summa);
            }
        }

        private void SaveBooking(int guestId, int hotelId, int adults, int children,
                                  string roomType, DateTime checkIn, DateTime checkOut, decimal summa)
        {
            try
            {
                using (var conn = new MySqlConnection(_conn))
                {
                    conn.Open();
                    var cmd = new MySqlCommand(@"
                        INSERT INTO booking
                            (guest_id, hotel_id, adults, children, room_type, check_in, check_out, booking_date, summa)
                        VALUES
                            (@gid, @hid, @adults, @children, @rtype, @cin, @cout, @bdate, @summa)", conn);

                    cmd.Parameters.AddWithValue("@gid", guestId);
                    cmd.Parameters.AddWithValue("@hid", hotelId);
                    cmd.Parameters.AddWithValue("@adults", adults);
                    cmd.Parameters.AddWithValue("@children", children);
                    cmd.Parameters.AddWithValue("@rtype", roomType);
                    cmd.Parameters.AddWithValue("@cin", checkIn);
                    cmd.Parameters.AddWithValue("@cout", checkOut);
                    cmd.Parameters.AddWithValue("@bdate", DateTime.Today);
                    cmd.Parameters.AddWithValue("@summa", summa);
                    cmd.ExecuteNonQuery();
                }

                string msg = _isUserMode
                    ? "Оплата прошла успешно!\nБронь добавлена. Ждём вас!"
                    : "Бронь успешно добавлена!";

                MessageBox.Show(msg, "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}