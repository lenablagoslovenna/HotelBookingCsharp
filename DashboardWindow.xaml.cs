using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace HotelBooking
{
    public partial class DashboardWindow : Window
    {
        private readonly string _connectionString;

        public DashboardWindow(string connectionString)
        {
            InitializeComponent();
            _connectionString = connectionString;
            Loaded += (s, e) => LoadDashboard();
        }

        private void LoadDashboard()
        {
            try
            {
                using (var conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();

                    // ── KPI 1: Всего гостей ──────────────────────────────────
                    TxtTotalGuests.Text = Scalar(conn,
                        "SELECT COUNT(*) FROM guest").ToString();

                    // ── KPI 2: Всего отелей ──────────────────────────────────
                    TxtTotalHotels.Text = Scalar(conn,
                        "SELECT COUNT(*) FROM hotel").ToString();

                    // ── KPI 3: Всего броней ──────────────────────────────────
                    int totalBookings = Convert.ToInt32(Scalar(conn,
                        "SELECT COUNT(*) FROM booking"));
                    TxtTotalBookings.Text = totalBookings.ToString();

                    // ── KPI 4: Общая выручка ─────────────────────────────────
                    object revObj = Scalar(conn,
                        "SELECT COALESCE(SUM(summa), 0) FROM booking");
                    decimal totalRevenue = Convert.ToDecimal(revObj);
                    TxtTotalRevenue.Text = totalRevenue.ToString("N0") + " MDL";

                    // ── KPI 5: Средняя сумма брони ───────────────────────────
                    object avgObj = Scalar(conn,
                        "SELECT COALESCE(AVG(summa), 0) FROM booking");
                    decimal avgBooking = Convert.ToDecimal(avgObj);
                    TxtAvgBooking.Text = avgBooking.ToString("N0") + " MDL";

                    // ── KPI 6: Средний рейтинг отелей ────────────────────────
                    object ratingObj = Scalar(conn,
                        "SELECT COALESCE(AVG(rating), 0) FROM hotel");
                    double avgRating = Convert.ToDouble(ratingObj);
                    TxtAvgRating.Text = avgRating.ToString("F1") + " / 5";

                    // ── KPI 7: Броней за текущий месяц ───────────────────────
                    int month = DateTime.Now.Month;
                    int year = DateTime.Now.Year;
                    object monthObj = Scalar(conn,
                        $"SELECT COUNT(*) FROM booking WHERE MONTH(booking_date)={month} AND YEAR(booking_date)={year}");
                    TxtMonthBookings.Text = monthObj.ToString();

                    // ── KPI 8: Средняя длительность (ночей) ──────────────────
                    object nightsObj = Scalar(conn,
                        "SELECT COALESCE(AVG(DATEDIFF(check_out, check_in)), 0) FROM booking");
                    double avgNights = Convert.ToDouble(nightsObj);
                    TxtAvgNights.Text = avgNights.ToString("F1");

                    // ── Топ-5 отелей по выручке ──────────────────────────────
                    var daHotels = new MySqlDataAdapter(@"
                        SELECT h.nazvanie AS Отель,
                            COALESCE(SUM(b.summa), 0) AS Выручка_raw,
                            CONCAT(CAST(COALESCE(SUM(b.summa), 0) AS CHAR), ' MDL') AS Выручка
                        FROM hotel h
                        LEFT JOIN booking b ON h.hotel_id = b.hotel_id
                        GROUP BY h.hotel_id, h.nazvanie
                        ORDER BY Выручка_raw DESC
                        LIMIT 5", conn);
                    var dtHotels = new DataTable();
                    daHotels.Fill(dtHotels);
                    GridTopHotels.ItemsSource = dtHotels.DefaultView;

                    var barData = new List<(string Label, double Value)>();
                    foreach (DataRow row in dtHotels.Rows)
                        barData.Add((row["Отель"].ToString(), Convert.ToDouble(row["Выручка_raw"])));

                    // ── Типы номеров ──────────────────────────────────────────
                    var daRooms = new MySqlDataAdapter(@"
                        SELECT
                            room_type AS Тип,
                            COUNT(*) AS Броней_raw,
                            ROUND(COUNT(*) * 100.0 / NULLIF((SELECT COUNT(*) FROM booking), 0), 1) AS Процент_raw,
                            CONCAT(CAST(ROUND(COUNT(*) * 100.0 / NULLIF((SELECT COUNT(*) FROM booking), 0), 1) AS CHAR), '%') AS Процент
                        FROM booking
                        GROUP BY room_type
                        ORDER BY Броней_raw DESC", conn);
                    var dtRooms = new DataTable();
                    daRooms.Fill(dtRooms);

                    var dtRoomsView = dtRooms.Copy();
                    dtRoomsView.Columns.Remove("Броней_raw");
                    dtRoomsView.Columns.Remove("Процент_raw");
                    if (!dtRoomsView.Columns.Contains("Броней"))
                    {
                        dtRoomsView.Columns.Add("Броней", typeof(int));
                        for (int i = 0; i < dtRooms.Rows.Count; i++)
                            dtRoomsView.Rows[i]["Броней"] = dtRooms.Rows[i]["Броней_raw"];
                    }
                    GridRoomTypes.ItemsSource = dtRoomsView.DefaultView;

                    var donutData = new List<(string Label, double Value)>();
                    foreach (DataRow row in dtRooms.Rows)
                        donutData.Add((row["Тип"].ToString(), Convert.ToDouble(row["Броней_raw"])));

                    // ── Последние 5 броней ────────────────────────────────────
                    var daRecent = new MySqlDataAdapter(@"
                        SELECT
                            CONCAT(g.first_name, ' ', g.last_name) AS Гость,
                            h.nazvanie AS Отель,
                            CONCAT(CAST(b.summa AS CHAR), ' MDL') AS Сумма
                        FROM booking b
                        JOIN guest   g ON b.guest_id = g.guest_id
                        JOIN hotel   h ON b.hotel_id = h.hotel_id
                        ORDER BY b.booking_id DESC
                        LIMIT 5", conn);
                    var dtRecent = new DataTable();
                    daRecent.Fill(dtRecent);
                    GridRecentBookings.ItemsSource = dtRecent.DefaultView;

                    TxtSubtitle.Text = $"Обновлено: {DateTime.Now:dd.MM.yyyy HH:mm}";
                    TxtStatus.Text = $"Данные успешно загружены. Гости — {TxtTotalGuests.Text}, отели — {TxtTotalHotels.Text}, брони — {totalBookings}.";

                    Dispatcher.InvokeAsync(() =>
                    {
                        DrawBarChart(CanvasBarChart, barData);
                        DrawDonutChart(CanvasDonutChart, DonutLegend, donutData);
                    }, System.Windows.Threading.DispatcherPriority.Loaded);
                }
            }
            catch (Exception ex)
            {
                TxtStatus.Text = "Ошибка загрузки: " + ex.Message;
                MessageBox.Show("Ошибка загрузки дашборда:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Bar Chart ────────────────────────────────────────────────────────
        private void DrawBarChart(Canvas canvas, List<(string Label, double Value)> data)
        {
            canvas.Children.Clear();
            if (data == null || data.Count == 0) return;

            canvas.UpdateLayout();
            double canvasW = canvas.ActualWidth > 0 ? canvas.ActualWidth : 460;
            double canvasH = canvas.ActualHeight > 0 ? canvas.ActualHeight : 160;

            double padL = 10, padR = 10, padT = 18, padB = 30;
            double chartW = canvasW - padL - padR;
            double chartH = canvasH - padT - padB;

            double maxVal = 0;
            foreach (var d in data) if (d.Value > maxVal) maxVal = d.Value;
            if (maxVal == 0) return;

            var colors = new[]
            {
                "#3D5A80", "#7B1040", "#28A745", "#FEBC2E",
                "#6A1B9A", "#E84545", "#2196F3", "#FF9800"
            };

            double slotW = chartW / data.Count;
            double barW = slotW * 0.55;

            for (int i = 0; i < data.Count; i++)
            {
                double barH = (data[i].Value / maxVal) * chartH;
                double x = padL + i * slotW + (slotW - barW) / 2;
                double y = padT + chartH - barH;

                var guide = new Rectangle
                {
                    Width = barW,
                    Height = chartH,
                    Fill = new SolidColorBrush(Color.FromArgb(0x18, 0x00, 0x00, 0x00)),
                    RadiusX = 4,
                    RadiusY = 4
                };
                Canvas.SetLeft(guide, x);
                Canvas.SetTop(guide, padT);
                canvas.Children.Add(guide);

                var rect = new Rectangle
                {
                    Width = barW,
                    Height = Math.Max(barH, 2),
                    Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colors[i % colors.Length])),
                    RadiusX = 4,
                    RadiusY = 4
                };
                Canvas.SetLeft(rect, x);
                Canvas.SetTop(rect, y);
                canvas.Children.Add(rect);

                var valTxt = new TextBlock
                {
                    Text = ((long)data[i].Value).ToString("N0"),
                    FontSize = 9.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x44)),
                    TextAlignment = TextAlignment.Center,
                    Width = slotW
                };
                Canvas.SetLeft(valTxt, padL + i * slotW);
                Canvas.SetTop(valTxt, y - 15);
                canvas.Children.Add(valTxt);

                string labelText = data[i].Label.Length > 11
                    ? data[i].Label.Substring(0, 10) + "…"
                    : data[i].Label;
                var label = new TextBlock
                {
                    Text = labelText,
                    FontSize = 9.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88)),
                    TextAlignment = TextAlignment.Center,
                    Width = slotW,
                    TextWrapping = TextWrapping.NoWrap
                };
                Canvas.SetLeft(label, padL + i * slotW);
                Canvas.SetTop(label, padT + chartH + 6);
                canvas.Children.Add(label);
            }
        }

        // ── Donut Chart ──────────────────────────────────────────────────────
        private void DrawDonutChart(Canvas canvas, StackPanel legend,
                                    List<(string Label, double Value)> data)
        {
            canvas.Children.Clear();
            legend.Children.Clear();
            if (data == null || data.Count == 0) return;

            canvas.UpdateLayout();
            double size = Math.Min(
                canvas.ActualWidth > 0 ? canvas.ActualWidth : 160,
                canvas.ActualHeight > 0 ? canvas.ActualHeight : 160);
            double cx = size / 2;
            double cy = size / 2;
            double outerR = size / 2 - 4;
            double innerR = outerR * 0.58;

            double total = 0;
            foreach (var d in data) total += d.Value;
            if (total == 0) return;

            var colors = new[]
            {
                "#3D5A80", "#7B1040", "#FEBC2E", "#28A745",
                "#6A1B9A", "#E84545", "#2196F3", "#FF9800"
            };

            double startAngle = -Math.PI / 2;

            for (int i = 0; i < data.Count; i++)
            {
                double sweep = (data[i].Value / total) * 2 * Math.PI;
                double drawSweep = Math.Max(sweep - 0.03, 0.01);
                double endAngle = startAngle + drawSweep;

                var color = (Color)ColorConverter.ConvertFromString(colors[i % colors.Length]);

                var path = new Path
                {
                    Fill = new SolidColorBrush(color),
                    Stroke = new SolidColorBrush(Colors.White),
                    StrokeThickness = 2
                };

                var geo = new PathGeometry();
                var fig = new PathFigure { IsClosed = true, IsFilled = true };

                fig.StartPoint = new Point(
                    cx + outerR * Math.Cos(startAngle),
                    cy + outerR * Math.Sin(startAngle));

                fig.Segments.Add(new ArcSegment(
                    new Point(cx + outerR * Math.Cos(endAngle),
                              cy + outerR * Math.Sin(endAngle)),
                    new Size(outerR, outerR), 0,
                    drawSweep > Math.PI,
                    SweepDirection.Clockwise, true));

                fig.Segments.Add(new LineSegment(
                    new Point(cx + innerR * Math.Cos(endAngle),
                              cy + innerR * Math.Sin(endAngle)), true));

                fig.Segments.Add(new ArcSegment(
                    new Point(cx + innerR * Math.Cos(startAngle),
                              cy + innerR * Math.Sin(startAngle)),
                    new Size(innerR, innerR), 0,
                    drawSweep > Math.PI,
                    SweepDirection.Counterclockwise, true));

                geo.Figures.Add(fig);
                path.Data = geo;
                canvas.Children.Add(path);

                double pct = Math.Round(data[i].Value / total * 100, 1);
                var row = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 0, 0, 6)
                };
                row.Children.Add(new Border
                {
                    Width = 10,
                    Height = 10,
                    CornerRadius = new CornerRadius(2),
                    Background = new SolidColorBrush(color),
                    Margin = new Thickness(0, 2, 6, 0)
                });
                row.Children.Add(new TextBlock
                {
                    Text = $"{data[i].Label}  {pct}%",
                    FontSize = 11,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x44))
                });
                legend.Children.Add(row);

                startAngle += sweep;
            }

            var totalTxt = new TextBlock
            {
                Text = total.ToString("N0"),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1C, 0x2B, 0x4A)),
                TextAlignment = TextAlignment.Center,
                Width = innerR * 2
            };
            Canvas.SetLeft(totalTxt, cx - innerR);
            Canvas.SetTop(totalTxt, cy - 12);
            canvas.Children.Add(totalTxt);

            var totalLabel = new TextBlock
            {
                Text = "всего",
                FontSize = 10,
                Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88)),
                TextAlignment = TextAlignment.Center,
                Width = innerR * 2
            };
            Canvas.SetLeft(totalLabel, cx - innerR);
            Canvas.SetTop(totalLabel, cy + 4);
            canvas.Children.Add(totalLabel);
        }

        // ── Scalar helper ────────────────────────────────────────────────────
        private static object Scalar(MySqlConnection conn, string sql)
        {
            using (var cmd = new MySqlCommand(sql, conn))
                return cmd.ExecuteScalar() ?? 0;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}