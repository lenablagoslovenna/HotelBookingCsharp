using System;
using System.Data;
using System.IO;
using System.Text;
using System.Windows;

namespace HotelBooking
{
    public partial class PrintPreviewWindow : Window
    {
        private readonly DataTable _data;
        private readonly string _tableTitle;

        public PrintPreviewWindow(DataTable data, string tableTitle)
        {
            InitializeComponent();
            _data = data;
            _tableTitle = tableTitle;
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            string html = BuildHtml();
            string tmpPath = Path.Combine(Path.GetTempPath(), "hotel_print_preview.html");
            File.WriteAllText(tmpPath, html, Encoding.UTF8);
            PreviewBrowser.Navigate(new Uri(tmpPath));
        }

        private string BuildHtml()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html><head><meta charset='utf-8'>");
            sb.AppendLine("<meta http-equiv='X-UA-Compatible' content='IE=edge'>");
            sb.AppendLine("<style>");
            sb.AppendLine(@"
        * { box-sizing: border-box; margin: 0; padding: 0; }

        html, body {
            font-family: Arial, sans-serif;
            font-size: 14px;
            color: #1a1a2e;
            background: #fff;
            padding: 12px 16px;
        }

        .header {
            border-bottom: 3px solid #3D5A80;
            padding-bottom: 8px;
            margin-bottom: 10px;
            overflow: hidden;
        }
        .header-title {
            font-size: 20px;
            font-weight: bold;
            color: #3D5A80;
            float: left;
        }
        .header-meta {
            font-size: 12px;
            color: #888;
            float: right;
            text-align: right;
        }

        .row-count {
            font-size: 12px;
            color: #6b7a99;
            background: #eef2f8;
            padding: 3px 10px;
            margin-bottom: 8px;
            display: inline-block;
        }

        table {
            width: 100%;
            border-collapse: collapse;
            font-size: 13px;
            table-layout: fixed;
        }
        thead tr {
            background-color: #3D5A80;
        }
        th {
            color: #ffffff;
            padding: 8px 6px;
            text-align: left;
            font-size: 12px;
            font-weight: bold;
            overflow: hidden;
        }
        td {
            padding: 6px 6px;
            border-bottom: 1px solid #dde2ea;
            color: #1a1a2e;
            overflow: hidden;
        }
        tr.even td {
            background-color: #f7f9fc;
        }
        tr:last-child td {
            border-bottom: none;
        }

        .footer {
            margin-top: 10px;
            padding-top: 6px;
            border-top: 1px solid #dde2ea;
            font-size: 11px;
            color: #aaa;
            overflow: hidden;
        }
        .footer-left  { float: left; }
        .footer-right { float: right; }

        @media print {
            html, body { padding: 8mm 10mm; }
            thead tr { background-color: #3D5A80 !important; -webkit-print-color-adjust: exact; }
            tr.even td { background-color: #f7f9fc !important; -webkit-print-color-adjust: exact; }
            @page { size: A4 portrait; margin: 0; }
        }
            ");
            sb.AppendLine("</style></head><body>");

            // Шапка
            sb.AppendLine("<div class='header'>");
            sb.AppendLine($"  <div class='header-title'>{System.Net.WebUtility.HtmlEncode(_tableTitle)}</div>");
            sb.AppendLine($"  <div class='header-meta'>Дата: {DateTime.Now:dd.MM.yyyy} &nbsp; {DateTime.Now:HH:mm}</div>");
            sb.AppendLine("</div>");

            // Счётчик
            sb.AppendLine($"<div class='row-count'>Записей: {_data.Rows.Count}</div>");

            // Таблица
            sb.AppendLine("<table>");
            sb.AppendLine("<colgroup>");
            int colCount = _data.Columns.Count;
            int colWidth = 100 / colCount;
            int remainder = 100 - colWidth * colCount;
            for (int i = 0; i < colCount; i++)
            {
                int w = colWidth + (i == 0 ? remainder : 0);
                sb.AppendLine($"<col style='width:{w}%'>");
            }
            sb.AppendLine("</colgroup>");

            sb.AppendLine("<thead><tr>");
            foreach (DataColumn col in _data.Columns)
                sb.AppendLine($"<th>{System.Net.WebUtility.HtmlEncode(col.ColumnName)}</th>");
            sb.AppendLine("</tr></thead><tbody>");

            int rowIndex = 0;
            foreach (DataRow row in _data.Rows)
            {
                // IE не поддерживает nth-child нормально — добавляем класс вручную
                string cls = (rowIndex % 2 == 1) ? " class='even'" : "";
                sb.AppendLine($"<tr{cls}>");
                foreach (DataColumn col in _data.Columns)
                {
                    string val = row[col] == DBNull.Value ? "—" : row[col].ToString();
                    sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(val)}</td>");
                }
                sb.AppendLine("</tr>");
                rowIndex++;
            }

            sb.AppendLine("</tbody></table>");

            // Подвал
            sb.AppendLine("<div class='footer'>");
            sb.AppendLine("  <span class='footer-left'>Гостиница — Система управления бронированием</span>");
            sb.AppendLine($"  <span class='footer-right'>Всего записей: {_data.Rows.Count}</span>");
            sb.AppendLine("</div>");

            sb.AppendLine("</body></html>");
            return sb.ToString();
        }

        private void BtnPrint_Click(object sender, RoutedEventArgs e)
        {
            PreviewBrowser.InvokeScript("execScript",
                new object[] { "window.print();", "JavaScript" });
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}