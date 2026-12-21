using System.Data;

namespace SLib.DesktopApp;

internal sealed class ReturnDeskView : UserControl
{
    readonly SqlLibrary db;
    readonly TextBox search = new();
    readonly ComboBox modeFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 152 };
    readonly DataGridView grid = new();
    readonly ToolStripStatusLabel countLabel = new();
    readonly Button returnBtn = ModernTheme.PrimaryButton("Nhận trả sách", 142);
    readonly Button renewBtn = ModernTheme.SecondaryButton("Gia hạn mượn", 114);
    readonly Button lostBtn = ModernTheme.DangerButton("Báo mất sách", 110);
    readonly string? initialSearch;
    string currentMode = "Borrowed";

    public ReturnDeskView(SqlLibrary db, string? initialSearch = null)
    {
        this.db = db;
        this.initialSearch = initialSearch;
        BackColor = ModernTheme.Canvas;
        Font = ModernTheme.BodyFont;
        ForeColor = ModernTheme.TextPrimary;

        var header = ModernTheme.CreatePageHeader(
            AppStrings.T("Nhận trả sách", "Return Desk"),
            AppStrings.T("Chọn 1 hoặc nhiều sách đang mượn để trả lẻ / trả hàng loạt, gia hạn hoặc báo mất (Enter trong ô tìm kiếm để trả nhanh)",
                         "Select one or more borrowed books for single/batch return, renew or report lost (press Enter in search box for instant return)"));
        returnBtn.Text = AppStrings.T("Nhận trả sách", "Return Book");
        renewBtn.Text = AppStrings.T("Gia hạn mượn", "Renew Loan");
        lostBtn.Text = AppStrings.T("Báo mất sách", "Report Lost");

        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = ModernTheme.Canvas,
            Padding = new Padding(20, 8, 20, 8),
            Margin = Padding.Empty
        };

        ModernTheme.StyleInput(modeFilter);
        modeFilter.DisplayMember = "Text";
        modeFilter.ValueMember = "Key";
        modeFilter.DataSource = new[]
        {
            new { Key = "Borrowed", Text = AppStrings.T("Đang mượn", "Borrowed") },
            new { Key = "Overdue", Text = AppStrings.T("Quá hạn", "Overdue") },
            new { Key = "All", Text = AppStrings.T("Tất cả lịch sử", "All History") }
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

        returnBtn.Visible = false;
        renewBtn.Visible = false;
        lostBtn.Visible = false;

        bar.Controls.Add(ModernTheme.CreateSearchBox(search, AppStrings.T("Mã phiếu, độc giả, mã vạch (Enter)...", "Loan code, reader, barcode (Enter)..."), 260));
        bar.Controls.Add(modeFilter);
        bar.Controls.AddRange([returnBtn, renewBtn, lostBtn, refreshBtn, exportBtn]);

        returnBtn.Click += (_, _) => Run(OpenReturnOrBatchDialog);
        renewBtn.Click += (_, _) => Run(RenewSelectedItem);
        lostBtn.Click += (_, _) => Run(OpenLostDialog);
        refreshBtn.Click += (_, _) => Run(LoadRows);
        exportBtn.Click += (_, _) => Run(ExportCsv);

        ModernTheme.StyleGrid(grid, fillColumns: true);
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.MultiSelect = true;
        grid.SelectionChanged += (_, _) => UpdateActionVisibility();
        grid.DataBindingComplete += (_, _) => { grid.ClearSelection(); UpdateActionVisibility(); };
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0 && returnBtn.Visible) Run(OpenReturnOrBatchDialog); };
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
        Controls.Add(header);
        Controls.Add(status);

        search.TextChanged += (_, _) => Filter();
        search.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            if (grid.Rows.Count == 0 && currentMode != "Borrowed" && !string.IsNullOrWhiteSpace(search.Text))
            {
                currentMode = "Borrowed";
                modeFilter.SelectedValue = "Borrowed";
                Run(LoadRows);
            }
            if (grid.Rows.Count == 1)
            {
                grid.Rows[0].Selected = true;
                if (returnBtn.Visible) Run(OpenReturnOrBatchDialog);
            }
        };
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!string.IsNullOrWhiteSpace(initialSearch))
            search.Text = initialSearch;
        Run(LoadRows);
    }

    DataRow[] SelectedBorrowedRows() => grid.SelectedRows.Cast<DataGridViewRow>()
        .Select(r => (r.DataBoundItem as DataRowView)?.Row)
        .Where(r => r != null && r["Ngày trả"] == DBNull.Value && r["ItemStatus"].ToString() == "Borrowed")
        .Cast<DataRow>()
        .ToArray();

    void UpdateActionVisibility()
    {
        var borrowed = SelectedBorrowedRows();
        int totalSel = grid.SelectedRows.Count;
        bool allBorrowed = totalSel > 0 && borrowed.Length == totalSel;
        returnBtn.Visible = allBorrowed;
        if (allBorrowed)
        {
            returnBtn.Text = borrowed.Length > 1
                ? AppStrings.T($"Nhận trả ({borrowed.Length} cuốn)", $"Return ({borrowed.Length} books)")
                : AppStrings.T("Nhận trả sách", "Return Book");
        }
        renewBtn.Visible = allBorrowed && borrowed.Length == 1;
        lostBtn.Visible = allBorrowed && borrowed.Length == 1;
    }

    void OpenReturnOrBatchDialog()
    {
        var borrowed = SelectedBorrowedRows();
        if (borrowed.Length > 1) OpenBatchReturnDialog(borrowed);
        else OpenReturnDialog();
    }

    void OpenBatchReturnDialog(DataRow[] rows)
    {
        decimal totalSuggestedOverdue = rows.Sum(r =>
        {
            int late = Convert.ToInt32(r["Trễ (ngày)"]);
            return late > 0 ? late * SqlLibrary.DefaultOverdueFinePerDay : 0m;
        });

        using var dialog = ModernTheme.CreateDialog(AppStrings.T($"Nhận trả hàng loạt ({rows.Length} cuốn)", $"Batch Return ({rows.Length} books)"), 540, 420);
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(22, 14, 22, 10),
            BackColor = ModernTheme.Canvas
        };

        var previewLines = rows.Take(6).Select(r =>
        {
            int late = Convert.ToInt32(r["Trễ (ngày)"]);
            string lateTag = late > 0 ? AppStrings.T($" (trễ {late} ngày)", $" ({late}d overdue)") : "";
            return $"• {r["Tên sách"]} ({r["Mã vạch"]}) — {r["Độc giả"]}{lateTag}";
        }).ToList();
        if (rows.Length > 6) previewLines.Add(AppStrings.T($"… và {rows.Length - 6} cuốn khác", $"… and {rows.Length - 6} more"));

        body.Controls.Add(new Label
        {
            Text = string.Join("\r\n", previewLines),
            Font = ModernTheme.SmallFont,
            ForeColor = ModernTheme.TextPrimary,
            AutoSize = true,
            MaximumSize = new Size(480, 0),
            Margin = new Padding(0, 0, 0, 10)
        });

        var condition = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Text", ValueMember = "Key", BindingContext = new BindingContext() };
        ModernTheme.StyleInput(condition);
        condition.DataSource = new[] { "New", "Good", "Fair", "Damaged" }
            .Select(ch => new { Key = ch, Text = AppStrings.EnumLabel("CopyCondition", ch) }).ToList();
        condition.SelectedValue = "Good";

        var autoFineCheck = new CheckBox
        {
            Text = totalSuggestedOverdue > 0
                ? AppStrings.T($"Tự động lập phiếu phạt trễ hạn / hư hỏng (dự kiến phạt trễ: {totalSuggestedOverdue:N0} VNĐ)", $"Auto-create overdue / damage fines (estimated overdue: {totalSuggestedOverdue:N0} VND)")
                : AppStrings.T("Tự động lập phiếu phạt nếu chọn tình trạng Hư hỏng", "Auto-create damage fine if condition is Damaged"),
            Checked = true,
            AutoSize = true,
            Margin = new Padding(0, 8, 0, 6)
        };

        var notes = new TextBox { Dock = DockStyle.Top, PlaceholderText = AppStrings.T("Ghi chú chung cho đợt trả (tùy chọn)...", "Batch return note (optional)...") };
        ModernTheme.StyleInput(notes);

        body.Controls.Add(ModernTheme.FieldLabel(AppStrings.T("Tình trạng chung các cuốn thu hồi", "Condition for all returned books"), true));
        body.Controls.Add(condition);
        body.Controls.Add(autoFineCheck);
        body.Controls.Add(ModernTheme.FieldLabel(AppStrings.T("Ghi chú trả sách", "Return Notes")));
        body.Controls.Add(notes);

        int returnedCount = 0;
        List<string> waitlistAlerts = [];
        List<string> fineCodes = [];

        var cancel = ModernTheme.SecondaryButton(AppStrings.T("Hủy", "Cancel"));
        cancel.DialogResult = DialogResult.Cancel;
        var confirm = ModernTheme.PrimaryButton(AppStrings.T($"Xác nhận trả {rows.Length} cuốn", $"Return {rows.Length} Books"), 168);
        confirm.Click += (_, _) => Run(() =>
        {
            string condKey = condition.SelectedValue?.ToString() ?? "Good";
            var batch = rows.Select(r =>
            {
                int itemId = Convert.ToInt32(r["LoanItemId"]);
                int late = Convert.ToInt32(r["Trễ (ngày)"]);
                decimal? acqPrice = r["AcquisitionPrice"] == DBNull.Value ? null : Convert.ToDecimal(r["AcquisitionPrice"]);
                decimal? fineAmt = null;
                string? reason = null;
                if (autoFineCheck.Checked)
                {
                    decimal suggested = SqlLibrary.SuggestFineAmount(late, condKey, acqPrice);
                    if (suggested > 0)
                    {
                        fineAmt = suggested;
                        reason = !string.IsNullOrWhiteSpace(notes.Text)
                            ? notes.Text.Trim()
                            : (condKey == "Damaged" && late > 0
                                ? $"Trễ hạn {late} ngày và làm hư hỏng sách"
                                : condKey == "Damaged"
                                    ? "Làm hư hỏng sách khi trả"
                                    : $"Trả sách trễ hạn {late} ngày");
                    }
                }
                return (itemId, condKey, fineAmt, reason, (string?)notes.Text);
            }).ToArray();

            (returnedCount, waitlistAlerts, fineCodes) = db.ReturnBatchWithWaitlistCheck(batch);
            dialog.DialogResult = DialogResult.OK;
        });

        dialog.Controls.Add(body);
        dialog.Controls.Add(ModernTheme.CreateDialogFooter(confirm, cancel));
        dialog.AcceptButton = confirm;
        dialog.CancelButton = cancel;

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadRows();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(AppStrings.T($"Đã nhận trả thành công {returnedCount} cuốn sách!", $"Successfully returned {returnedCount} books!"));
            if (fineCodes.Count > 0)
                sb.AppendLine(AppStrings.T($"• Đã tự động lập {fineCodes.Count} phiếu phạt: {string.Join(", ", fineCodes)}", $"• Auto-created {fineCodes.Count} fines: {string.Join(", ", fineCodes)}"));
            if (waitlistAlerts.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine(AppStrings.T("CẢNH BÁO ĐẶT TRƯỚC (KHÔNG CẤT LÊN KỆ):", "WAITLIST ALERTS (KEEP AT DESK):"));
                foreach (var a in waitlistAlerts) sb.AppendLine("• " + a);
            }
            MessageBox.Show(this, sb.ToString().Trim(),
                waitlistAlerts.Count > 0 ? AppStrings.T("Có độc giả đang đặt trước!", "Waitlist Alert!") : AppStrings.T("Nhận trả hàng loạt thành công", "Batch Return Complete"),
                MessageBoxButtons.OK, waitlistAlerts.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }
    }

    void LoadRows()
    {
        var table = db.ListReturnDeskItems(currentMode);
        grid.DataSource = table;
        foreach (DataGridViewColumn c in grid.Columns)
        {
            c.Visible = c.Name is not "LoanItemId" and not "AcquisitionPrice" && (currentMode == "All" || c.Name is not "Ngày trả" and not "ReturnCondition");
            c.MinimumWidth = 28;
            if (c.Name == "ItemStatus") c.HeaderText = "Trạng thái";
            else if (c.Name == "ReturnCondition") c.HeaderText = "TT khi trả";
            c.FillWeight = c.Name switch
            {
                "Mã phiếu" => 100,
                "Mã thẻ" => 62,
                "Độc giả" => 120,
                "Điện thoại" => 82,
                "Tên sách" => 140,
                "Mã vạch" => 110,
                "Vị trí cất kệ" => 125,
                "Gia hạn" => 62,
                "Trễ (ngày)" => 65,
                _ => 82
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
        countLabel.Text = $"{t.DefaultView.Count} / {t.Rows.Count} dòng mượn  ·  Chọn dòng Đang mượn để hiện nút xử lý";
        UpdateActionVisibility();
    }

    void FormatCell(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.ColumnIndex >= grid.Columns.Count) return;
        string col = grid.Columns[e.ColumnIndex].Name;
        if (col == "Trễ (ngày)" && e.Value != null && e.Value != DBNull.Value && Convert.ToInt32(e.Value) > 0 && e.CellStyle != null)
        {
            e.Value = $"{e.Value} ngày";
            e.FormattingApplied = true;
            e.CellStyle.ForeColor = ModernTheme.Danger;
            e.CellStyle.Font = ModernTheme.LabelFont;
            return;
        }
        ModernTheme.ApplyStatusFormatting(e, col);
    }

    DataRow CurrentRow()
    {
        if (grid.SelectedRows.Count != 1 || grid.SelectedRows[0].DataBoundItem is not DataRowView drv)
            throw new Exception("Vui lòng chọn một dòng sách đang mượn.");
        return drv.Row;
    }

    void OpenReturnDialog()
    {
        var row = CurrentRow();
        if (row["Ngày trả"] != DBNull.Value || row["ItemStatus"].ToString() != "Borrowed")
            throw new Exception("Bản sách này đã được xử lý trả hoặc báo mất trước đó.");

        int itemId = Convert.ToInt32(row["LoanItemId"]);
        int lateDays = Convert.ToInt32(row["Trễ (ngày)"]);
        decimal? acqPrice = row["AcquisitionPrice"] == DBNull.Value ? null : Convert.ToDecimal(row["AcquisitionPrice"]);
        string shelf = row["Vị trí cất kệ"].ToString()!;
        string title = row["Tên sách"].ToString()!;
        string barcode = row["Mã vạch"].ToString()!;
        string reader = row["Độc giả"].ToString()!;

        using var dialog = ModernTheme.CreateDialog("Xác nhận nhận trả sách", 510, 460);
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(24, 16, 24, 12),
            BackColor = ModernTheme.Canvas
        };

        var infoCard = ModernTheme.CreateCard(new Padding(14));
        infoCard.Dock = DockStyle.Top;
        infoCard.AutoSize = true;
        var infoText = new Label
        {
            Text = $"Sách: {title}\r\nMã vạch: {barcode}  ·  Độc giả: {reader}\r\nVị trí xếp lại kệ: {shelf}" +
                   (acqPrice.HasValue ? $"  ·  Giá nhập: {acqPrice.Value:N0} VNĐ" : ""),
            Font = ModernTheme.BodyFont,
            ForeColor = ModernTheme.TextPrimary,
            Dock = DockStyle.Top,
            AutoSize = true
        };
        infoCard.Controls.Add(infoText);
        body.Controls.Add(infoCard);

        if (lateDays > 0)
        {
            body.Controls.Add(new Label
            {
                Text = $"! Sách trả trễ hạn {lateDays} ngày (đề xuất phạt {lateDays * SqlLibrary.DefaultOverdueFinePerDay:N0} VNĐ).",
                BackColor = ModernTheme.DangerSoft,
                ForeColor = ModernTheme.Danger,
                Font = ModernTheme.LabelFont,
                Dock = DockStyle.Top,
                Height = 32,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 10, 0),
                Margin = new Padding(0, 8, 0, 0)
            });
        }

        var condition = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Text", ValueMember = "Key", BindingContext = new BindingContext() };
        ModernTheme.StyleInput(condition);
        condition.DataSource = new[] { "New", "Good", "Fair", "Damaged" }
            .Select(ch => new { Key = ch, Text = AppStrings.EnumLabel("CopyCondition", ch) }).ToList();
        condition.SelectedValue = "Good";

        string SelectedCondition() => condition.SelectedValue?.ToString() ?? "Good";

        var fineBox = new NumericUpDown
        {
            Dock = DockStyle.Top,
            Minimum = 0,
            Maximum = 100000000,
            Increment = 5000,
            ThousandsSeparator = true,
            Value = SqlLibrary.SuggestFineAmount(lateDays, "Good", acqPrice)
        };
        ModernTheme.StyleInput(fineBox);

        condition.SelectedIndexChanged += (_, _) =>
        {
            fineBox.Value = SqlLibrary.SuggestFineAmount(lateDays, SelectedCondition(), acqPrice);
        };

        var notes = new TextBox { Dock = DockStyle.Top, PlaceholderText = "Ghi chú tình trạng khi nhận trả / lý do phạt (tùy chọn)..." };
        ModernTheme.StyleInput(notes);

        body.Controls.Add(ModernTheme.FieldLabel("Tình trạng sách khi thu hồi", true));
        body.Controls.Add(condition);
        body.Controls.Add(ModernTheme.FieldLabel("Tiền phạt lập tự động (VNĐ — đặt 0 nếu không phạt)"));
        body.Controls.Add(fineBox);
        body.Controls.Add(ModernTheme.FieldLabel("Ghi chú trả sách"));
        body.Controls.Add(notes);
        body.Controls.Add(new Label
        {
            Text = AppStrings.T(
                "Nếu chọn Hư hỏng, bản sách chuyển sang Ngừng lưu hành. Nếu tiền phạt > 0, phiếu phạt Chưa thanh toán sẽ được lập tự động.",
                "Selecting Damaged withdraws the copy. If fine > 0, an Unpaid fine record is automatically created."),
            Font = ModernTheme.SmallFont,
            ForeColor = ModernTheme.TextMuted,
            AutoSize = true,
            MaximumSize = new Size(455, 0),
            Margin = new Padding(0, 8, 0, 0)
        });

        string? waitlistAlert = null;
        string? fineCode = null;
        var cancel = ModernTheme.SecondaryButton("Hủy");
        cancel.DialogResult = DialogResult.Cancel;
        var confirm = ModernTheme.PrimaryButton("Xác nhận nhận trả", 142);
        confirm.Click += (_, _) => Run(() =>
        {
            string condKey = SelectedCondition();
            decimal fineAmt = fineBox.Value;
            string reason = !string.IsNullOrWhiteSpace(notes.Text)
                ? notes.Text.Trim()
                : (condKey == "Damaged" && lateDays > 0
                    ? $"Trễ hạn {lateDays} ngày và làm hư hỏng sách"
                    : condKey == "Damaged"
                        ? "Làm hư hỏng sách khi trả"
                        : $"Trả sách trễ hạn {lateDays} ngày");
            (waitlistAlert, fineCode) = db.ReturnWithWaitlistCheck(itemId, condKey, notes.Text, fineAmt > 0 ? fineAmt : null, reason);
            dialog.DialogResult = DialogResult.OK;
        });

        dialog.Controls.Add(body);
        dialog.Controls.Add(ModernTheme.CreateDialogFooter(confirm, cancel));
        dialog.AcceptButton = confirm;
        dialog.CancelButton = cancel;

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadRows();
            string fineNote = string.IsNullOrEmpty(fineCode) ? "" : $"\r\nĐã lập phiếu phạt {fineCode} ({fineBox.Value:N0} VNĐ) tại mục Phạt & Đền bù.";
            if (!string.IsNullOrEmpty(waitlistAlert))
                MessageBox.Show(this, waitlistAlert + fineNote, "Có độc giả đang đặt trước!", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else if (SelectedCondition() != "Damaged" || !string.IsNullOrEmpty(fineCode))
                MessageBox.Show(this, $"Đã nhận trả sách “{title}”.\r\nVị trí cất lại kệ: {shelf}{fineNote}", "Nhận trả thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    void RenewSelectedItem()
    {
        var row = CurrentRow();
        if (row["Ngày trả"] != DBNull.Value || row["ItemStatus"].ToString() != "Borrowed")
            throw new Exception("Chỉ có thể gia hạn cho sách đang ở trạng thái mượn.");

        int itemId = Convert.ToInt32(row["LoanItemId"]);
        string title = row["Tên sách"].ToString()!;
        var (newDue, count, max) = db.RenewLoanItem(itemId);
        LoadRows();
        MessageBox.Show(this, $"Đã gia hạn sách “{title}” thành công (lần {count}/{max}).\r\nHạn trả mới: {newDue:dd/MM/yyyy}", "Gia hạn thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    void OpenLostDialog()
    {
        var row = CurrentRow();
        if (row["Ngày trả"] != DBNull.Value || row["ItemStatus"].ToString() != "Borrowed")
            throw new Exception("Chỉ có thể báo mất đối với sách đang ở trạng thái mượn.");

        int itemId = Convert.ToInt32(row["LoanItemId"]);
        decimal? acqPrice = row["AcquisitionPrice"] == DBNull.Value ? null : Convert.ToDecimal(row["AcquisitionPrice"]);
        string title = row["Tên sách"].ToString()!;
        string barcode = row["Mã vạch"].ToString()!;

        using var dialog = ModernTheme.CreateDialog("Xác nhận báo mất sách & lập đền bù", 470, 320);
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(22, 16, 22, 10), BackColor = ModernTheme.Canvas };
        body.Controls.Add(new Label
        {
            Text = $"Ghi nhận MẤT SÁCH cho bản “{title}” ({barcode}).\r\nBản sách sẽ chuyển sang trạng thái Lost và đóng dòng mượn này.",
            AutoSize = true,
            MaximumSize = new Size(415, 0),
            ForeColor = ModernTheme.TextPrimary,
            Margin = new Padding(0, 0, 0, 8)
        });

        var fineBox = new NumericUpDown
        {
            Dock = DockStyle.Top,
            Minimum = 0,
            Maximum = 100000000,
            Increment = 10000,
            ThousandsSeparator = true,
            Value = SqlLibrary.SuggestLostFineAmount(acqPrice)
        };
        ModernTheme.StyleInput(fineBox);
        var noteBox = new TextBox { Dock = DockStyle.Top, PlaceholderText = "Ghi chú tình huống báo mất (tùy chọn)..." };
        ModernTheme.StyleInput(noteBox);

        body.Controls.Add(ModernTheme.FieldLabel("Tiền đền bù mất sách (VNĐ — đặt 0 nếu miễn)", true));
        body.Controls.Add(fineBox);
        body.Controls.Add(ModernTheme.FieldLabel("Ghi chú"));
        body.Controls.Add(noteBox);

        string? fineCode = null;
        var cancel = ModernTheme.SecondaryButton("Hủy"); cancel.DialogResult = DialogResult.Cancel;
        var ok = ModernTheme.DangerButton("Xác nhận báo mất", 142);
        ok.Click += (_, _) => Run(() =>
        {
            fineCode = db.ReportLost(itemId, noteBox.Text, fineBox.Value > 0 ? fineBox.Value : null);
            dialog.DialogResult = DialogResult.OK;
        });

        dialog.Controls.Add(body);
        dialog.Controls.Add(ModernTheme.CreateDialogFooter(ok, cancel));
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadRows();
            string msg = $"Đã ghi nhận mất sách cho mã vạch {barcode}.";
            if (!string.IsNullOrEmpty(fineCode))
                msg += $"\r\nĐã lập phiếu đền bù {fineCode} ({fineBox.Value:N0} VNĐ) tại mục Phạt & Đền bù.";
            MessageBox.Show(this, msg, "Đã cập nhật", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    void ExportCsv()
    {
        if (grid.DataSource is not DataTable t) return;
        using var f = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "TraSach.csv" };
        if (f.ShowDialog(this) != DialogResult.OK) return;
        string Q(object? v) => "\"" + (v?.ToString() ?? "").Replace("\"", "\"\"") + "\"";
        File.WriteAllLines(f.FileName,
            new[] { string.Join(",", t.Columns.Cast<DataColumn>().Select(c => Q(c.ColumnName))) }
                .Concat(t.DefaultView.Cast<DataRowView>().Select(r => string.Join(",", r.Row.ItemArray.Select(Q)))),
            new System.Text.UTF8Encoding(true));
    }

    void Run(Action action)
    {
        try
        {
            UseWaitCursor = true;
            action();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Nhận trả sách", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            UseWaitCursor = false;
        }
    }
}
