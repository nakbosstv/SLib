using System.Data;

namespace SLib.DesktopApp;

internal sealed class FinesView : UserControl
{
    readonly SqlLibrary db;
    readonly TextBox search = new();
    readonly ComboBox modeFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 158 };
    readonly DataGridView grid = new();
    readonly ToolStripStatusLabel countLabel = new();
    readonly Label unpaidMetric = new();
    readonly Label paidMetric = new();
    readonly Label waivedMetric = new();

    readonly Button payBtn = ModernTheme.PrimaryButton("Thu tiền phạt", 154);
    readonly Button waiveBtn = ModernTheme.SecondaryButton("Miễn giảm", 96);
    readonly Button receiptBtn = ModernTheme.SecondaryButton("In biên lai", 104);
    string currentMode = "Unpaid";

    public FinesView(SqlLibrary db)
    {
        this.db = db;
        BackColor = ModernTheme.Canvas;
        Font = ModernTheme.BodyFont;
        ForeColor = ModernTheme.TextPrimary;

        var addBtn = ModernTheme.PrimaryButton(AppStrings.T("+ Lập phiếu phạt", "+ New Fine"), 136);
        addBtn.Click += (_, _) => Run(AddManualFine);

        var header = ModernTheme.CreatePageHeader(
            AppStrings.T("Phạt & Đền bù", "Fines & Penalties"),
            AppStrings.T("Chọn 1 hoặc nhiều phiếu phạt cùng độc giả để thu lẻ / thu gộp, miễn giảm hoặc in biên lai thu tiền",
                         "Select one or more fines of the same reader for single/batch collection, waiver or receipt printing"),
            addBtn);
        payBtn.Text = AppStrings.T("Thu tiền phạt", "Collect Payment");
        waiveBtn.Text = AppStrings.T("Miễn giảm", "Waive Fine");
        receiptBtn.Text = AppStrings.T("In biên lai", "Print Receipt");

        var kpiFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            WrapContents = true,
            BackColor = ModernTheme.Canvas,
            Padding = new Padding(20, 10, 20, 4)
        };
        kpiFlow.Controls.Add(BuildMiniCard(AppStrings.T("Tổng nợ phạt chưa thu", "Unpaid Fines Total"), unpaidMetric, ModernTheme.Danger));
        kpiFlow.Controls.Add(BuildMiniCard(AppStrings.T("Tổng tiền phạt đã thu", "Collected Fines Total"), paidMetric, ModernTheme.Accent));
        kpiFlow.Controls.Add(BuildMiniCard(AppStrings.T("Tổng đã miễn giảm", "Waived Fines Total"), waivedMetric, ModernTheme.TextSecondary));

        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = ModernTheme.Canvas,
            Padding = new Padding(20, 4, 20, 8)
        };

        ModernTheme.StyleInput(modeFilter);
        modeFilter.DisplayMember = "Text";
        modeFilter.ValueMember = "Key";
        modeFilter.DataSource = new[]
        {
            new { Key = "Unpaid", Text = AppStrings.T("Chưa thanh toán", "Unpaid") },
            new { Key = "Paid", Text = AppStrings.T("Đã xử lý", "Resolved") },
            new { Key = "All", Text = AppStrings.T("Tất cả phiếu phạt", "All Fines") }
        };
        modeFilter.Margin = new Padding(0, 3, 12, 4);
        modeFilter.SelectedIndexChanged += (_, _) =>
        {
            if (modeFilter.SelectedValue is string key && key != currentMode)
            {
                currentMode = key;
                Run(LoadRows);
            }
        };

        var refreshBtn = ModernTheme.SecondaryButton(AppStrings.T("Làm mới", "Refresh"), 84);
        var exportBtn = ModernTheme.SecondaryButton(AppStrings.T("Xuất CSV", "Export CSV"), 86);

        payBtn.Visible = false;
        waiveBtn.Visible = false;
        receiptBtn.Visible = false;
        payBtn.Click += (_, _) => Run(PaySelected);
        waiveBtn.Click += (_, _) => Run(WaiveSelected);
        receiptBtn.Click += (_, _) => Run(PrintSelectedReceipt);
        refreshBtn.Click += (_, _) => Run(LoadRows);
        exportBtn.Click += (_, _) => Run(ExportCsv);

        bar.Controls.Add(ModernTheme.CreateSearchBox(search, AppStrings.T("Tìm mã phạt, mã thẻ, độc giả, tên sách...", "Search fine code, member, book..."), 260));
        bar.Controls.Add(modeFilter);
        bar.Controls.AddRange([payBtn, waiveBtn, receiptBtn, refreshBtn, exportBtn]);

        ModernTheme.StyleGrid(grid, fillColumns: true);
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.MultiSelect = true;
        grid.SelectionChanged += (_, _) => UpdateActionVisibility();
        grid.DataBindingComplete += (_, _) => { grid.ClearSelection(); UpdateActionVisibility(); };
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0 && payBtn.Visible) Run(PaySelected); };
        grid.CellFormatting += FormatCell;

        var gridHost = new Panel { Dock = DockStyle.Fill, BackColor = ModernTheme.Canvas, Padding = new Padding(20, 0, 20, 12) };
        var card = ModernTheme.CreateCard(new Padding(1));
        card.Dock = DockStyle.Fill;
        card.Controls.Add(grid);
        gridHost.Controls.Add(card);

        var status = new StatusStrip
        {
            Renderer = new ModernTheme.FlatToolStripRenderer(),
            BackColor = ModernTheme.Surface,
            ForeColor = ModernTheme.TextMuted,
            Font = ModernTheme.SmallFont,
            Padding = new Padding(20, 3, 20, 3)
        };
        countLabel.ForeColor = ModernTheme.TextMuted;
        status.Items.Add(countLabel);

        Controls.Add(gridHost);
        Controls.Add(bar);
        Controls.Add(kpiFlow);
        Controls.Add(header);
        Controls.Add(status);

        search.TextChanged += (_, _) => Filter();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Run(LoadRows);
    }

    static Panel BuildMiniCard(string title, Label valueLabel, Color accent)
    {
        var card = new Panel
        {
            Size = new Size(220, 68),
            BackColor = ModernTheme.Surface,
            Margin = new Padding(0, 0, 12, 6),
            Padding = new Padding(14, 10, 12, 8)
        };
        card.Paint += (s, e) =>
        {
            if (s is not Panel p) return;
            using var border = new Pen(ModernTheme.Border, 1);
            e.Graphics.DrawRectangle(border, 0, 0, p.Width - 1, p.Height - 1);
            using var bar = new SolidBrush(accent);
            e.Graphics.FillRectangle(bar, 1, 1, p.Width - 2, 3);
        };
        var lbl = new Label { Text = title, Font = ModernTheme.SmallFont, ForeColor = ModernTheme.TextMuted, Dock = DockStyle.Top, Height = 20, UseMnemonic = false };
        valueLabel.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
        valueLabel.ForeColor = accent;
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.Text = "0 VNĐ";
        card.Controls.Add(valueLabel);
        card.Controls.Add(lbl);
        return card;
    }

    DataRow[] SelectedRows() => grid.SelectedRows.Cast<DataGridViewRow>()
        .Select(r => (r.DataBoundItem as DataRowView)?.Row)
        .Where(r => r != null).Cast<DataRow>().ToArray();

    void UpdateActionVisibility()
    {
        var rows = SelectedRows();
        bool sameMember = rows.Length > 0 && rows.Select(r => r["Mã thẻ"].ToString()).Distinct().Count() == 1;
        bool allUnpaid = rows.Length > 0 && rows.All(r => r["FineStatus"].ToString() == "Unpaid");
        bool allPaid = rows.Length > 0 && rows.All(r => r["FineStatus"].ToString() == "Paid");

        payBtn.Visible = sameMember && allUnpaid;
        if (payBtn.Visible)
        {
            decimal sum = rows.Sum(r => Convert.ToDecimal(r["Số tiền (VNĐ)"]));
            payBtn.Text = rows.Length > 1
                ? AppStrings.T($"Thu gộp ({rows.Length} · {sum:N0}đ)", $"Collect ({rows.Length} · {sum:N0})")
                : AppStrings.T("Thu tiền phạt", "Collect Payment");
        }
        waiveBtn.Visible = rows.Length == 1 && allUnpaid;
        receiptBtn.Visible = sameMember && allPaid;
    }

    void LoadRows()
    {
        var totals = db.GetFineTotals();
        unpaidMetric.Text = $"{totals.UnpaidTotal:N0} VNĐ ({totals.UnpaidCount})";
        paidMetric.Text = $"{totals.PaidTotal:N0} VNĐ";
        waivedMetric.Text = $"{totals.WaivedTotal:N0} VNĐ";

        var table = db.ListFines(currentMode);
        grid.DataSource = table;
        foreach (DataGridViewColumn c in grid.Columns)
        {
            c.Visible = c.Name != "FineId";
            c.MinimumWidth = 28;
            if (c.Name == "FineStatus") c.HeaderText = "Trạng thái";
            c.FillWeight = c.Name switch
            {
                "Mã phạt" => 100,
                "Mã thẻ" => 65,
                "Độc giả" => 125,
                "Điện thoại" => 85,
                "Loại phạt" => 95,
                "Sách liên quan" => 130,
                "Số tiền (VNĐ)" => 95,
                "Lý do / Ghi chú" => 150,
                _ => 85
            };
        }
        grid.ClearSelection();
        Filter();
        UpdateActionVisibility();
    }

    void Filter()
    {
        if (grid.DataSource is not DataTable t) return;
        string q = search.Text.Trim();
        var escaped = q.Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
        t.DefaultView.RowFilter = q == "" ? "" : string.Join(" OR ", t.Columns.Cast<DataColumn>().Select(c => $"CONVERT([{c.ColumnName}], 'System.String') LIKE '%{escaped}%'"));
        countLabel.Text = $"{t.DefaultView.Count} / {t.Rows.Count} phiếu phạt  ·  Chọn dòng Chưa thanh toán để hiện nút Thu tiền phạt / Miễn giảm";
        UpdateActionVisibility();
    }

    void FormatCell(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.ColumnIndex >= grid.Columns.Count) return;
        string col = grid.Columns[e.ColumnIndex].Name;
        if (col == "Số tiền (VNĐ)" && e.Value != null && e.Value != DBNull.Value)
        {
            e.Value = $"{Convert.ToDecimal(e.Value):N0} đ";
            e.FormattingApplied = true;
            if (e.CellStyle != null) e.CellStyle.Font = ModernTheme.LabelFont;
            return;
        }
        if (col == "FineStatus" && e.Value != null && e.CellStyle != null)
        {
            string s = e.Value.ToString() ?? "";
            e.CellStyle.Font = ModernTheme.LabelFont;
            e.CellStyle.ForeColor = s switch
            {
                "Unpaid" => ModernTheme.Danger,
                "Paid" => ModernTheme.Accent,
                _ => ModernTheme.TextMuted
            };
            e.Value = AppStrings.EnumLabel("FineStatus", s);
            e.FormattingApplied = true;
            return;
        }
        ModernTheme.ApplyStatusFormatting(e, col);
    }

    DataRow CurrentRow()
    {
        if (grid.SelectedRows.Count != 1 || grid.SelectedRows[0].DataBoundItem is not DataRowView drv)
            throw new Exception("Vui lòng chọn một phiếu phạt.");
        return drv.Row;
    }

    void PaySelected()
    {
        var rows = SelectedRows();
        if (rows.Length == 0)
            throw new Exception("Vui lòng chọn ít nhất một phiếu phạt chưa thanh toán.");
        if (rows.Any(r => r["FineStatus"].ToString() != "Unpaid"))
            throw new Exception("Tất cả phiếu phạt được chọn phải đang ở trạng thái Chưa thanh toán.");
        if (rows.Select(r => r["Mã thẻ"].ToString()).Distinct().Count() != 1)
            throw new Exception("Chỉ có thể thu gộp các phiếu phạt của cùng một độc giả.");

        string reader = rows[0]["Độc giả"].ToString()!;
        string memberCode = rows[0]["Mã thẻ"].ToString()!;
        decimal totalAmount = rows.Sum(r => Convert.ToDecimal(r["Số tiền (VNĐ)"]));
        string title = rows.Length == 1
            ? AppStrings.T($"Thu tiền phạt — {rows[0]["Mã phạt"]}", $"Collect Fine — {rows[0]["Mã phạt"]}")
            : AppStrings.T($"Thu gộp {rows.Length} phiếu phạt", $"Batch Collect ({rows.Length} Fines)");

        using var d = ModernTheme.CreateDialog(title, 470, 290);
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(22, 16, 22, 10), BackColor = ModernTheme.Canvas };
        body.Controls.Add(new Label
        {
            Text = $"Độc giả: {reader} ({memberCode})\r\nSố phiếu thu: {rows.Length}  ·  Tổng tiền cần thu: {totalAmount:N0} VNĐ",
            Font = ModernTheme.BodyBoldFont,
            ForeColor = ModernTheme.TextPrimary,
            AutoSize = true,
            MaximumSize = new Size(415, 0),
            Margin = new Padding(0, 0, 0, 10)
        });
        var noteBox = new TextBox { Dock = DockStyle.Top, PlaceholderText = AppStrings.T("Ghi chú thu tiền (VD: Thu tiền mặt / Chuyển khoản)...", "Payment note (Cash / Transfer)...") };
        ModernTheme.StyleInput(noteBox);
        body.Controls.Add(ModernTheme.FieldLabel(AppStrings.T("Ghi chú biên lai", "Receipt Note")));
        body.Controls.Add(noteBox);

        var openReceiptCheck = new CheckBox
        {
            Text = AppStrings.T("Xuất và mở biên lai thu tiền (.html) sẵn in ngay sau khi thu", "Export & open printable receipt (.html) right after payment"),
            Checked = false,
            AutoSize = true,
            Margin = new Padding(0, 10, 0, 0)
        };
        body.Controls.Add(openReceiptCheck);

        (int PaidCount, decimal TotalAmount, string MemberName, string MemberCode, List<(string FineCode, string FineType, decimal Amount, string Reason)> Items)? receiptData = null;
        var cancel = ModernTheme.SecondaryButton(AppStrings.T("Hủy", "Cancel")); cancel.DialogResult = DialogResult.Cancel;
        var ok = ModernTheme.PrimaryButton(AppStrings.T("Xác nhận đã thu", "Confirm Payment"), 142);
        ok.Click += (_, _) => Run(() =>
        {
            receiptData = db.PayFinesBatch(rows.Select(r => Convert.ToInt32(r["FineId"])).ToArray(), noteBox.Text);
            d.DialogResult = DialogResult.OK;
        });

        d.Controls.Add(body);
        d.Controls.Add(ModernTheme.CreateDialogFooter(ok, cancel));
        d.AcceptButton = ok;
        d.CancelButton = cancel;
        if (d.ShowDialog(this) == DialogResult.OK && receiptData.HasValue)
        {
            LoadRows();
            if (openReceiptCheck.Checked)
                OpenHtmlReceipt(receiptData.Value.MemberName, receiptData.Value.MemberCode, receiptData.Value.TotalAmount, receiptData.Value.Items);
            else
                MessageBox.Show(this, $"Đã xác nhận thu {receiptData.Value.TotalAmount:N0} VNĐ ({receiptData.Value.PaidCount} phiếu) cho độc giả {receiptData.Value.MemberName}.",
                    AppStrings.T("Thu phạt thành công", "Payment Recorded"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    void PrintSelectedReceipt()
    {
        var rows = SelectedRows();
        if (rows.Length == 0 || rows.Any(r => r["FineStatus"].ToString() != "Paid"))
            throw new Exception("Chọn một hoặc nhiều phiếu phạt Đã thanh toán của cùng độc giả để in biên lai.");
        if (rows.Select(r => r["Mã thẻ"].ToString()).Distinct().Count() != 1)
            throw new Exception("Chỉ xuất biên lai cho các phiếu của cùng một độc giả.");

        var items = rows.Select(r => (
            r["Mã phạt"].ToString()!,
            r["Loại phạt"].ToString()!,
            Convert.ToDecimal(r["Số tiền (VNĐ)"]),
            r["Lý do / Ghi chú"].ToString()!
        )).ToList();
        OpenHtmlReceipt(rows[0]["Độc giả"].ToString()!, rows[0]["Mã thẻ"].ToString()!, items.Sum(x => x.Item3), items);
    }

    void OpenHtmlReceipt(string memberName, string memberCode, decimal totalAmount, List<(string FineCode, string FineType, decimal Amount, string Reason)> items)
    {
        string H(string s) => System.Net.WebUtility.HtmlEncode(s);
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SLib", "Receipts");
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, $"BienLai_{memberCode}_{DateTime.Now:yyyyMMdd_HHmmss}.html");

        var rowsHtml = string.Join("", items.Select(x =>
            $"<tr><td>{H(x.FineCode)}</td><td>{H(AppStrings.EnumLabel("FineType", x.FineType))}</td><td>{H(x.Reason)}</td><td style='text-align:right;font-weight:600'>{x.Amount:N0} đ</td></tr>"));

        string html = $$"""
            <!doctype html>
            <html lang="vi">
            <head>
              <meta charset="utf-8" />
              <title>Biên lai thu tiền phạt — {{H(memberCode)}}</title>
              <style>
                body { font-family: 'Segoe UI', Arial, sans-serif; color: #1e293b; max-width: 720px; margin: 32px auto; padding: 0 20px; }
                .box { border: 1px solid #cbd5e1; border-radius: 6px; padding: 28px; }
                h1 { margin: 0 0 4px; color: #1e4e8c; font-size: 20px; }
                .sub { color: #64748b; font-size: 13px; margin-bottom: 18px; }
                .meta { background: #f8fafc; border: 1px solid #e2e8f0; padding: 12px 16px; margin-bottom: 18px; font-size: 14px; }
                table { width: 100%; border-collapse: collapse; font-size: 14px; }
                th, td { border-bottom: 1px solid #e2e8f0; padding: 9px 8px; text-align: left; }
                th { background: #eef4fb; color: #1c2d46; }
                .total { text-align: right; margin-top: 16px; font-size: 17px; font-weight: 700; color: #1e4e8c; }
                .actions { margin-top: 22px; text-align: right; }
                button { background: #1e4e8c; color: #fff; border: 0; padding: 8px 18px; border-radius: 4px; cursor: pointer; font-size: 14px; }
                @media print { .actions { display: none; } body { margin: 0; } .box { border: 0; } }
              </style>
            </head>
            <body>
              <div class="box">
                <h1>{{H(AppSettings.Current.LibraryName)}}</h1>
                <div class="sub">BIÊN LAI THU TIỀN PHẠT / ĐỀN BÙ THƯ VIỆN · Ngày lập: {{DateTime.Now:dd/MM/yyyy HH:mm}}</div>
                <div class="meta">
                  <strong>Độc giả:</strong> {{H(memberName)}} &nbsp;|&nbsp; <strong>Mã thẻ:</strong> {{H(memberCode)}}
                </div>
                <table>
                  <thead><tr><th>Mã phạt</th><th>Loại phạt</th><th>Lý do / Ghi chú</th><th style="text-align:right">Số tiền</th></tr></thead>
                  <tbody>{{rowsHtml}}</tbody>
                </table>
                <div class="total">Tổng tiền đã thu: {{totalAmount:N0}} VNĐ</div>
                <div class="actions"><button onclick="window.print()">In biên lai</button></div>
              </div>
            </body>
            </html>
            """;

        File.WriteAllText(file, html, new System.Text.UTF8Encoding(true));
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = file, UseShellExecute = true });
    }

    void WaiveSelected()
    {
        var row = CurrentRow();
        if (row["FineStatus"].ToString() != "Unpaid")
            throw new Exception("Phiếu phạt này đã được xử lý trước đó.");

        int fineId = Convert.ToInt32(row["FineId"]);
        string code = row["Mã phạt"].ToString()!;

        using var d = ModernTheme.CreateDialog($"Miễn giảm phạt — {code}", 440, 240);
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(22, 16, 22, 10), BackColor = ModernTheme.Canvas };
        var reasonBox = new TextBox { Dock = DockStyle.Top, PlaceholderText = "Nhập rõ lý do miễn giảm (bắt buộc để lưu kiểm toán)..." };
        ModernTheme.StyleInput(reasonBox);
        body.Controls.Add(ModernTheme.FieldLabel("Lý do miễn giảm phạt", true));
        body.Controls.Add(reasonBox);

        var cancel = ModernTheme.SecondaryButton("Hủy"); cancel.DialogResult = DialogResult.Cancel;
        var ok = ModernTheme.PrimaryButton("Xác nhận miễn giảm", 150);
        ok.Click += (_, _) => Run(() =>
        {
            db.WaiveFine(fineId, reasonBox.Text);
            d.DialogResult = DialogResult.OK;
        });

        d.Controls.Add(body);
        d.Controls.Add(ModernTheme.CreateDialogFooter(ok, cancel));
        d.AcceptButton = ok;
        d.CancelButton = cancel;
        if (d.ShowDialog(this) == DialogResult.OK) LoadRows();
    }

    void AddManualFine()
    {
        using var d = ModernTheme.CreateDialog("Lập phiếu phạt mới", 480, 380);
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(22, 16, 22, 10), BackColor = ModernTheme.Canvas };

        var members = DatabaseView.Lookup(db.Query("SELECT MemberId, MemberCode + ' — ' + FullName AS FullName FROM dbo.Members ORDER BY FullName"), "MemberId");
        var typeCombo = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Text", ValueMember = "Key", BindingContext = new BindingContext() };
        ModernTheme.StyleInput(typeCombo);
        typeCombo.DataSource = new[] { "Overdue", "Damaged", "Lost", "Other" }
            .Select(ch => new { Key = ch, Text = AppStrings.EnumLabel("FineType", ch) }).ToList();
        typeCombo.SelectedValue = "Other";

        var amountBox = new NumericUpDown { Dock = DockStyle.Top, Minimum = 1000, Maximum = 100000000, Increment = 5000, ThousandsSeparator = true, Value = 20000 };
        ModernTheme.StyleInput(amountBox);
        var reasonBox = new TextBox { Dock = DockStyle.Top, PlaceholderText = "Lý do lập phiếu phạt..." };
        ModernTheme.StyleInput(reasonBox);

        body.Controls.Add(ModernTheme.FieldLabel("Độc giả", true));
        body.Controls.Add(members);
        body.Controls.Add(ModernTheme.FieldLabel("Loại phạt", true));
        body.Controls.Add(typeCombo);
        body.Controls.Add(ModernTheme.FieldLabel("Số tiền phạt (VNĐ)", true));
        body.Controls.Add(amountBox);
        body.Controls.Add(ModernTheme.FieldLabel("Lý do / Ghi chú", true));
        body.Controls.Add(reasonBox);

        var cancel = ModernTheme.SecondaryButton("Hủy"); cancel.DialogResult = DialogResult.Cancel;
        var save = ModernTheme.PrimaryButton("Lập phiếu phạt", 130);
        save.Click += (_, _) => Run(() =>
        {
            if (members.SelectedValue is not int memberId)
                throw new Exception("Vui lòng chọn độc giả.");
            db.CreateManualFine(memberId, typeCombo.SelectedValue?.ToString() ?? "Other", amountBox.Value, reasonBox.Text);
            d.DialogResult = DialogResult.OK;
        });

        d.Controls.Add(body);
        d.Controls.Add(ModernTheme.CreateDialogFooter(save, cancel));
        d.AcceptButton = save;
        d.CancelButton = cancel;
        if (d.ShowDialog(this) == DialogResult.OK) LoadRows();
    }

    void ExportCsv()
    {
        if (grid.DataSource is not DataTable t) return;
        using var f = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "PhatDenBu.csv" };
        if (f.ShowDialog(this) != DialogResult.OK) return;
        string Q(object? v) => "\"" + (v?.ToString() ?? "").Replace("\"", "\"\"") + "\"";
        File.WriteAllLines(f.FileName,
            new[] { string.Join(",", t.Columns.Cast<DataColumn>().Select(c => Q(c.ColumnName))) }
                .Concat(t.DefaultView.Cast<DataRowView>().Select(r => string.Join(",", r.Row.ItemArray.Select(Q)))),
            new System.Text.UTF8Encoding(true));
    }

    void Run(Action action)
    {
        try { UseWaitCursor = true; action(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Phạt & Đền bù", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        finally { UseWaitCursor = false; }
    }
}
