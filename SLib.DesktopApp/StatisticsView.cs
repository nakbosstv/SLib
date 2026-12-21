using System.Data;

namespace SLib.DesktopApp;

internal sealed class StatisticsView : UserControl
{
    public StatisticsView(
        DataTable summary,
        DataTable overdue,
        DataTable? topBooks = null,
        Action? onOpenBooks = null,
        Action? onOpenBorrow = null,
        Action? onOpenReturn = null,
        Action? onOpenReceiving = null,
        Action<string>? onOpenReturnForBarcode = null)
    {
        BackColor = ModernTheme.Canvas;
        Font = ModernTheme.BodyFont;
        ForeColor = ModernTheme.TextPrimary;

        var quickRow = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = Padding.Empty
        };
        if (onOpenBorrow != null)
        {
            var b = ModernTheme.PrimaryButton(AppStrings.T("+ Lập phiếu mượn", "+ New Loan"), 136);
            b.Click += (_, _) => onOpenBorrow();
            quickRow.Controls.Add(b);
        }
        if (onOpenReturn != null)
        {
            var b = ModernTheme.SecondaryButton(AppStrings.T("Nhận trả sách", "Return Desk"), 110);
            b.Click += (_, _) => onOpenReturn();
            quickRow.Controls.Add(b);
        }
        if (onOpenReceiving != null)
        {
            var b = ModernTheme.SecondaryButton(AppStrings.T("Nhập kho", "Receiving"), 90);
            b.Click += (_, _) => onOpenReceiving();
            quickRow.Controls.Add(b);
        }
        if (onOpenBooks != null)
        {
            var b = ModernTheme.SecondaryButton(AppStrings.T("Đầu sách", "Books"), 84);
            b.Click += (_, _) => onOpenBooks();
            quickRow.Controls.Add(b);
        }

        var header = ModernTheme.CreatePageHeader(
            AppStrings.T("Bảng điều khiển", "Dashboard"),
            AppStrings.T("Tổng quan kho tài liệu, hoạt động mượn trả và cảnh báo quá hạn theo thời gian thực",
                         "Real-time library inventory, circulation metrics and overdue alerts"),
            quickRow.Controls.Count > 0 ? quickRow : null);

        var kpiFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = ModernTheme.Canvas,
            Padding = new Padding(24, 6, 16, 12),
            Margin = Padding.Empty
        };

        foreach (DataRow row in summary.Rows)
        {
            string rawTitle = row[0]?.ToString() ?? "";
            int value = Convert.ToInt32(row[1]);
            bool alert = rawTitle is "Quá hạn" or "Nợ phạt" && value > 0;
            Color accent = alert ? ModernTheme.Danger : ModernTheme.Accent;
            kpiFlow.Controls.Add(CreateMetricCard(AppStrings.KpiLabel(rawTitle), value, accent, alert));
        }

        var bodyHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ModernTheme.Canvas,
            Padding = new Padding(24, 4, 24, 20)
        };

        var tabs = new TabControl { Dock = DockStyle.Fill, Font = ModernTheme.BodyFont };

        var overdueTab = new TabPage(AppStrings.T($"Quá hạn cần thu hồi ({overdue.Rows.Count})", $"Overdue Follow-up ({overdue.Rows.Count})"))
        {
            BackColor = ModernTheme.Canvas,
            Padding = new Padding(0, 6, 0, 0)
        };
        var overdueCard = ModernTheme.CreateCard(new Padding(1));
        overdueCard.Dock = DockStyle.Fill;

        var cardHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 48,
            BackColor = ModernTheme.Surface,
            Padding = new Padding(16, 8, 16, 8)
        };
        cardHeader.Paint += (s, e) =>
        {
            if (s is not Panel p) return;
            using var pen = new Pen(ModernTheme.Border, 1);
            e.Graphics.DrawLine(pen, 0, p.Height - 1, p.Width, p.Height - 1);
        };
        var cardTitle = new Label
        {
            Text = AppStrings.T(
                overdue.Rows.Count > 0
                    ? $"Danh sách quá hạn cần thu hồi ({overdue.Rows.Count}) — nhấp đúp dòng để mở Quầy Nhận trả xử lý ngay"
                    : "Danh sách quá hạn cần thu hồi (0)",
                overdue.Rows.Count > 0
                    ? $"Overdue Items ({overdue.Rows.Count}) — double-click a row to jump to Return Desk"
                    : "Overdue Items (0)"),
            Font = ModernTheme.CardTitleFont,
            ForeColor = overdue.Rows.Count > 0 ? ModernTheme.Danger : ModernTheme.TextPrimary,
            AutoSize = true,
            UseMnemonic = false,
            Dock = DockStyle.Left,
            TextAlign = ContentAlignment.MiddleLeft
        };
        cardHeader.Controls.Add(cardTitle);

        if (overdue.Rows.Count > 0)
        {
            var exportBtn = ModernTheme.SecondaryButton(AppStrings.T("Xuất CSV", "Export CSV"), 88);
            exportBtn.Dock = DockStyle.Right;
            exportBtn.Margin = Padding.Empty;
            exportBtn.Click += (_, _) => ExportTableCsv(overdue, "QuaHan.csv");
            cardHeader.Controls.Add(exportBtn);
        }

        if (overdue.Rows.Count == 0)
        {
            var empty = new Label
            {
                Text = AppStrings.T(
                    "Không có phiếu mượn nào quá hạn.\r\nTất cả các bản sách đang cho mượn đều còn trong thời hạn quy định.",
                    "No overdue items.\r\nAll currently borrowed copies are within their due dates."),
                Font = ModernTheme.BodyFont,
                ForeColor = ModernTheme.TextMuted,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = ModernTheme.Surface
            };
            overdueCard.Controls.Add(empty);
        }
        else
        {
            var grid = new DataGridView
            {
                DataSource = overdue,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                MultiSelect = false
            };
            ModernTheme.StyleGrid(grid, fillColumns: true);
            grid.CellFormatting += (_, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && e.ColumnIndex < grid.Columns.Count)
                    ModernTheme.ApplyStatusFormatting(e, grid.Columns[e.ColumnIndex].Name);
            };
            if (onOpenReturnForBarcode != null)
            {
                grid.CellDoubleClick += (_, e) =>
                {
                    if (e.RowIndex < 0) return;
                    if (grid.Rows[e.RowIndex].DataBoundItem is DataRowView drv)
                    {
                        string barcode = drv.Row.Table.Columns.Contains("Mã vạch")
                            ? drv.Row["Mã vạch"]?.ToString() ?? ""
                            : drv.Row[0]?.ToString() ?? "";
                        if (!string.IsNullOrWhiteSpace(barcode))
                            onOpenReturnForBarcode(barcode);
                    }
                };
            }
            overdueCard.Controls.Add(grid);
        }
        overdueCard.Controls.Add(cardHeader);
        overdueTab.Controls.Add(overdueCard);
        tabs.TabPages.Add(overdueTab);

        if (topBooks != null)
        {
            var topTab = new TabPage(AppStrings.T("Top sách mượn nhiều nhất", "Most Borrowed Books"))
            {
                BackColor = ModernTheme.Canvas,
                Padding = new Padding(0, 6, 0, 0)
            };
            var topCard = ModernTheme.CreateCard(new Padding(1));
            topCard.Dock = DockStyle.Fill;

            var topHeader = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = ModernTheme.Surface, Padding = new Padding(16, 8, 16, 8) };
            topHeader.Paint += (s, e) =>
            {
                if (s is not Panel p) return;
                using var pen = new Pen(ModernTheme.Border, 1);
                e.Graphics.DrawLine(pen, 0, p.Height - 1, p.Width, p.Height - 1);
            };
            topHeader.Controls.Add(new Label
            {
                Text = AppStrings.T("Top 10 đầu sách có lượt mượn cao nhất trong hệ thống", "Top 10 Most Borrowed Book Titles"),
                Font = ModernTheme.CardTitleFont,
                ForeColor = ModernTheme.TextPrimary,
                AutoSize = true,
                UseMnemonic = false,
                Dock = DockStyle.Left,
                TextAlign = ContentAlignment.MiddleLeft
            });
            if (topBooks.Rows.Count > 0)
            {
                var expTop = ModernTheme.SecondaryButton(AppStrings.T("Xuất CSV", "Export CSV"), 88);
                expTop.Dock = DockStyle.Right;
                expTop.Margin = Padding.Empty;
                expTop.Click += (_, _) => ExportTableCsv(topBooks, "TopSachMuonNhieu.csv");
                topHeader.Controls.Add(expTop);
            }

            if (topBooks.Rows.Count == 0)
            {
                topCard.Controls.Add(new Label
                {
                    Text = AppStrings.T("Chưa có dữ liệu lượt mượn nào để thống kê.", "No borrowing records yet."),
                    Font = ModernTheme.BodyFont,
                    ForeColor = ModernTheme.TextMuted,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = ModernTheme.Surface
                });
            }
            else
            {
                var topGrid = new DataGridView
                {
                    DataSource = topBooks,
                    ReadOnly = true,
                    AllowUserToAddRows = false,
                    AllowUserToDeleteRows = false,
                    MultiSelect = false
                };
                ModernTheme.StyleGrid(topGrid, fillColumns: true);
                topCard.Controls.Add(topGrid);
            }
            topCard.Controls.Add(topHeader);
            topTab.Controls.Add(topCard);
            tabs.TabPages.Add(topTab);
        }

        bodyHost.Controls.Add(tabs);

        Controls.Add(bodyHost);
        Controls.Add(kpiFlow);
        Controls.Add(header);
    }

    void ExportTableCsv(DataTable t, string defaultFileName)
    {
        using var f = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = defaultFileName };
        if (f.ShowDialog(this) != DialogResult.OK) return;
        string Q(object? v) => "\"" + (v?.ToString() ?? "").Replace("\"", "\"\"") + "\"";
        File.WriteAllLines(f.FileName,
            new[] { string.Join(",", t.Columns.Cast<DataColumn>().Select(c => Q(c.ColumnName))) }
                .Concat(t.Rows.Cast<DataRow>().Select(r => string.Join(",", r.ItemArray.Select(Q)))),
            new System.Text.UTF8Encoding(true));
    }

    static Panel CreateMetricCard(string label, int value, Color accent, bool isAlert)
    {
        var card = new Panel
        {
            Size = new Size(162, 92),
            BackColor = ModernTheme.Surface,
            Margin = new Padding(0, 0, 12, 12),
            Padding = new Padding(16, 14, 14, 10)
        };
        card.Paint += (s, e) =>
        {
            if (s is not Panel p) return;
            using var border = new Pen(ModernTheme.Border, 1);
            e.Graphics.DrawRectangle(border, 0, 0, p.Width - 1, p.Height - 1);
            using var bar = new SolidBrush(accent);
            e.Graphics.FillRectangle(bar, 1, 1, p.Width - 2, 3);
        };
        var lbl = new Label
        {
            Text = label,
            Font = ModernTheme.SmallFont,
            ForeColor = ModernTheme.TextMuted,
            Dock = DockStyle.Top,
            Height = 22
        };
        var num = new Label
        {
            Text = value.ToString("N0"),
            Font = ModernTheme.MetricFont,
            ForeColor = isAlert ? ModernTheme.Danger : ModernTheme.TextPrimary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft
        };
        card.Controls.Add(num);
        card.Controls.Add(lbl);
        return card;
    }
}
