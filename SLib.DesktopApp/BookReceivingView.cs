using System.Data;
using System.Globalization;
using System.Text;
using Microsoft.Data.SqlClient;

namespace SLib.DesktopApp;

internal sealed class BookReceivingView : UserControl
{
    sealed record QuickBookItem(int BookId, string Title, string Isbn, string DisplayText, string SearchKey)
    {
        public override string ToString() => DisplayText;
    }

    readonly SqlLibrary database;
    readonly DataGridView lines = new();
    readonly DateTimePicker receivedOn = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Width = 130, Font = ModernTheme.BodyFont };
    readonly ComboBox locationPicker = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 310, DisplayMember = "Text", ValueMember = "Id" };
    readonly TextBox priceBox = new() { Width = 150, PlaceholderText = "VD: 85000 (tùy chọn)" };
    readonly TextBox quickBookBox = new() { Width = 390 };
    readonly ListBox suggestionList = new()
    {
        Visible = false,
        IntegralHeight = false,
        BorderStyle = BorderStyle.FixedSingle,
        BackColor = ModernTheme.Surface,
        ForeColor = ModernTheme.TextPrimary,
        Font = ModernTheme.BodyFont
    };
    readonly NumericUpDown quickQty = new() { Minimum = 1, Maximum = 1000, Value = 1, Width = 74 };
    readonly Label summary = new() { AutoSize = true, UseMnemonic = false, Font = ModernTheme.BodyBoldFont, ForeColor = ModernTheme.TextSecondary, Padding = new Padding(20, 6, 20, 12) };
    DataTable activeBooksTable = new();
    List<QuickBookItem> allQuickBooks = [];
    AutoCompleteStringCollection titleAutoComplete = new();
    int? selectedQuickBookId;
    bool suppressSuggestionUpdate;

    public BookReceivingView(SqlLibrary database)
    {
        this.database = database;
        BackColor = ModernTheme.Canvas;
        Font = ModernTheme.BodyFont;
        ForeColor = ModernTheme.TextPrimary;

        ModernTheme.StyleInput(locationPicker);
        ModernTheme.StyleInput(priceBox);
        ModernTheme.StyleInput(quickBookBox);
        ModernTheme.StyleInput(quickQty);
        quickBookBox.PlaceholderText = AppStrings.T("Gõ tên sách, mã hoặc ISBN để gợi ý nhanh...", "Type title, ID or ISBN for instant suggestions...");
        ModernTheme.StyleGrid(lines, fillColumns: true);
        lines.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = AppStrings.T("Tên sách, mã sách hoặc ISBN", "Title, Book ID or ISBN"), FillWeight = 48 });
        lines.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = AppStrings.T("Số cuốn", "Quantity"), FillWeight = 14 });
        lines.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = AppStrings.T("Kết quả kiểm tra", "Validation Result"), ReadOnly = true, FillWeight = 38 });
        lines.EditingControlShowing += (_, e) =>
        {
            if (e.Control is not TextBox tb) return;
            if (lines.CurrentCell?.ColumnIndex == 0)
            {
                tb.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                tb.AutoCompleteSource = AutoCompleteSource.CustomSource;
                tb.AutoCompleteCustomSource = titleAutoComplete;
            }
            else
            {
                tb.AutoCompleteMode = AutoCompleteMode.None;
            }
        };
        lines.CellValueChanged += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex is < 0 or > 1) return;
            var row = lines.Rows[e.RowIndex];
            row.Cells[2].Value = null;
            row.ErrorText = "";
            summary.Text = "";
        };
        lines.RowsRemoved += (_, _) => summary.Text = "";
        lines.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 2 || e.Value == null) return;
            var msg = e.Value.ToString() ?? "";
            if (e.CellStyle == null) return;
            if (msg.StartsWith("Đã có") || msg.StartsWith("Sẽ thêm"))
            {
                e.CellStyle.ForeColor = ModernTheme.Accent;
                e.CellStyle.Font = ModernTheme.LabelFont;
            }
            else if (!string.IsNullOrWhiteSpace(msg))
            {
                e.CellStyle.ForeColor = ModernTheme.Danger;
                e.CellStyle.Font = ModernTheme.LabelFont;
            }
        };

        var header = ModernTheme.CreatePageHeader(
            AppStrings.T("Nhập kho hàng loạt", "Batch Book Receiving"),
            AppStrings.T("Gõ trực tiếp hoặc dán hai cột từ Excel (Tên / Mã sách / ISBN | Số cuốn); tự sinh mã vạch và gán sẵn kệ lưu trữ, giá nhập",
                         "Type or paste two columns from Excel (Title / Book ID / ISBN | Quantity); auto-generates barcodes with default shelf & price"));

        var configHost = new Panel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = ModernTheme.Canvas, Padding = new Padding(20, 8, 20, 4) };
        var configGroup = ModernTheme.CreateGroupBox(AppStrings.T("Thông tin lô nhập mặc định (áp dụng cho toàn bộ bản sách trong đợt)", "Default Batch Metadata (applied to all received copies)"), new Padding(12, 6, 12, 8));
        configGroup.Dock = DockStyle.Top;
        configGroup.AutoSize = true;
        configGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var configRows = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = ModernTheme.Surface,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        configRows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var configFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = ModernTheme.Surface,
            Margin = Padding.Empty,
            Padding = new Padding(0, 2, 0, 2)
        };

        static Label InlineLabel(string text) => new()
        {
            Text = text,
            Font = ModernTheme.LabelFont,
            ForeColor = ModernTheme.TextSecondary,
            AutoSize = true,
            UseMnemonic = false,
            Margin = new Padding(0, 8, 6, 4)
        };

        receivedOn.Margin = new Padding(0, 4, 16, 4);
        locationPicker.Margin = new Padding(0, 4, 6, 4);
        var addShelfBtn = ModernTheme.SecondaryButton(AppStrings.T("+ Thêm kệ…", "+ Shelf…"), 96);
        addShelfBtn.Margin = new Padding(0, 2, 16, 4);
        addShelfBtn.Click += (_, _) => Run(CreateQuickLocation);

        priceBox.Margin = new Padding(0, 5, 8, 4);
        priceBox.PlaceholderText = AppStrings.T("VD: 85000 (tùy chọn)", "e.g. 85000 (optional)");

        configFlow.Controls.AddRange([
            InlineLabel(AppStrings.T("Ngày nhận:", "Received:")), receivedOn,
            InlineLabel(AppStrings.T("Vị trí kệ:", "Shelf:")), locationPicker, addShelfBtn,
            InlineLabel(AppStrings.T("Giá nhập (VNĐ):", "Unit Price:")), priceBox
        ]);

        var quickFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = ModernTheme.Surface,
            Margin = Padding.Empty,
            Padding = new Padding(0, 4, 0, 2)
        };
        quickBookBox.Margin = new Padding(0, 5, 10, 4);
        quickQty.Margin = new Padding(0, 4, 10, 4);
        var addExistingBtn = ModernTheme.SecondaryButton(AppStrings.T("+ Thêm vào bảng", "+ Add Row"), 128);
        addExistingBtn.Margin = new Padding(0, 2, 0, 4);
        addExistingBtn.Click += (_, _) => Run(AddSelectedExistingBook);

        quickBookBox.TextChanged += (_, _) =>
        {
            if (suppressSuggestionUpdate) return;
            selectedQuickBookId = null;
            ShowSuggestions(quickBookBox.Text);
        };
        quickBookBox.Enter += (_, _) => ShowSuggestions(quickBookBox.Text);
        quickBookBox.Click += (_, _) => ShowSuggestions(quickBookBox.Text);
        quickBookBox.Leave += (_, _) =>
        {
            if (!suggestionList.Focused) suggestionList.Visible = false;
        };
        quickBookBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Down)
            {
                if (!suggestionList.Visible) ShowSuggestions(quickBookBox.Text);
                if (suggestionList.Items.Count > 0)
                {
                    e.SuppressKeyPress = true;
                    suggestionList.SelectedIndex = Math.Min(suggestionList.Items.Count - 1, suggestionList.SelectedIndex + 1);
                }
            }
            else if (e.KeyCode == Keys.Up && suggestionList.Visible && suggestionList.Items.Count > 0)
            {
                e.SuppressKeyPress = true;
                suggestionList.SelectedIndex = Math.Max(0, suggestionList.SelectedIndex - 1);
            }
            else if (e.KeyCode == Keys.Escape && suggestionList.Visible)
            {
                e.SuppressKeyPress = true;
                suggestionList.Visible = false;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                if (suggestionList.Visible && suggestionList.SelectedItem is QuickBookItem picked)
                {
                    AcceptSuggestion(picked);
                    quickQty.Focus();
                    quickQty.Select(0, quickQty.Text.Length);
                }
                else
                {
                    Run(AddSelectedExistingBook);
                }
            }
        };

        suggestionList.MouseMove += (_, e) =>
        {
            int idx = suggestionList.IndexFromPoint(e.Location);
            if (idx >= 0 && idx != suggestionList.SelectedIndex)
                suggestionList.SelectedIndex = idx;
        };
        suggestionList.MouseDown += (_, e) =>
        {
            int idx = suggestionList.IndexFromPoint(e.Location);
            if (idx >= 0 && suggestionList.Items[idx] is QuickBookItem picked)
            {
                AcceptSuggestion(picked);
                quickQty.Focus();
                quickQty.Select(0, quickQty.Text.Length);
            }
        };

        quickQty.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Run(AddSelectedExistingBook);
                quickBookBox.Focus();
            }
        };
        quickFlow.Controls.AddRange([
            InlineLabel(AppStrings.T("Chọn nhanh sách có sẵn:", "Quick-pick existing book:")), quickBookBox,
            InlineLabel(AppStrings.T("Số cuốn:", "Qty:")), quickQty,
            addExistingBtn
        ]);

        configRows.Controls.Add(configFlow, 0, 0);
        configRows.Controls.Add(quickFlow, 0, 1);
        configGroup.Controls.Add(configRows);
        configHost.Controls.Add(configGroup);

        var tools = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = ModernTheme.Canvas,
            Padding = new Padding(20, 4, 20, 8),
            Margin = Padding.Empty
        };

        var paste = ModernTheme.SecondaryButton(AppStrings.T("Dán từ Excel", "Paste Excel"), 114);
        var check = ModernTheme.SecondaryButton(AppStrings.T("Kiểm tra", "Validate"), 92);
        var clear = ModernTheme.SecondaryButton(AppStrings.T("Xóa bảng", "Clear"), 88);
        var receive = ModernTheme.PrimaryButton(AppStrings.T("Nhập kho", "Receive Books"), 122);
        tools.Controls.AddRange([receive, check, paste, clear]);

        var gridHost = new Panel { Dock = DockStyle.Fill, BackColor = ModernTheme.Canvas, Padding = new Padding(20, 0, 20, 4) };
        var card = ModernTheme.CreateCard(new Padding(1));
        card.Dock = DockStyle.Fill;
        card.Controls.Add(lines);
        gridHost.Controls.Add(card);

        summary.Dock = DockStyle.Bottom;

        Controls.Add(gridHost);
        Controls.Add(tools);
        Controls.Add(configHost);
        Controls.Add(header);
        Controls.Add(summary);
        Controls.Add(suggestionList);
        suggestionList.BringToFront();
        SizeChanged += (_, _) => { if (suggestionList.Visible) PositionSuggestionList(); };

        paste.Click += (_, _) => Run(Paste);
        check.Click += (_, _) => Run(() => ValidateLines());
        clear.Click += (_, _) => { lines.Rows.Clear(); summary.Text = ""; };
        receive.Click += (_, _) => Run(Receive);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Run(() => { LoadLocations(null); LoadExistingBooks(); });
    }

    static string FoldVietnamese(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        string formD = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);
        foreach (char ch in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(ch switch { 'đ' => 'd', 'Đ' => 'd', _ => char.ToLowerInvariant(ch) });
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    void LoadExistingBooks()
    {
        activeBooksTable = database.ListActiveBooksForReceiving();
        allQuickBooks = activeBooksTable.Rows.Cast<DataRow>().Select(r =>
        {
            int id = r.Field<int>("BookId");
            string title = r.Field<string>("Title")!.Trim();
            string isbn = r["ISBN"]?.ToString()?.Trim() ?? "";
            string display = r.Field<string>("DisplayText") ?? title;
            string searchKey = FoldVietnamese($"{title} {isbn} {id}");
            return new QuickBookItem(id, title, isbn, display, searchKey);
        }).ToList();

        var ac = new AutoCompleteStringCollection();
        foreach (var b in allQuickBooks) ac.Add(b.Title);
        titleAutoComplete = ac;

        selectedQuickBookId = null;
        suppressSuggestionUpdate = true;
        quickBookBox.Text = "";
        suppressSuggestionUpdate = false;
        suggestionList.Visible = false;
    }

    void PositionSuggestionList()
    {
        var screenPt = quickBookBox.PointToScreen(new Point(0, quickBookBox.Height + 1));
        var clientPt = PointToClient(screenPt);
        int visibleRows = Math.Min(8, Math.Max(1, suggestionList.Items.Count));
        suggestionList.Location = clientPt;
        suggestionList.Width = Math.Max(quickBookBox.Width + 120, 480);
        suggestionList.Height = visibleRows * (suggestionList.ItemHeight + 2) + 8;
        suggestionList.BringToFront();
    }

    void ShowSuggestions(string rawQuery)
    {
        string q = FoldVietnamese(rawQuery.Trim());
        var matches = string.IsNullOrEmpty(q)
            ? allQuickBooks.Take(10).ToList()
            : allQuickBooks
                .Where(b => b.SearchKey.Contains(q, StringComparison.Ordinal))
                .OrderBy(b => FoldVietnamese(b.Title).StartsWith(q, StringComparison.Ordinal) ? 0 : 1)
                .ThenBy(b => b.Title)
                .Take(10)
                .ToList();

        suggestionList.BeginUpdate();
        suggestionList.Items.Clear();
        foreach (var item in matches) suggestionList.Items.Add(item);
        suggestionList.EndUpdate();

        if (matches.Count == 0)
        {
            suggestionList.Visible = false;
            return;
        }
        suggestionList.SelectedIndex = 0;
        PositionSuggestionList();
        suggestionList.Visible = true;
    }

    void AcceptSuggestion(QuickBookItem picked)
    {
        suppressSuggestionUpdate = true;
        selectedQuickBookId = picked.BookId;
        quickBookBox.Text = picked.Title;
        quickBookBox.SelectionStart = quickBookBox.Text.Length;
        suppressSuggestionUpdate = false;
        suggestionList.Visible = false;
    }

    void AddSelectedExistingBook()
    {
        QuickBookItem? target = null;
        if (selectedQuickBookId.HasValue)
            target = allQuickBooks.FirstOrDefault(b => b.BookId == selectedQuickBookId.Value);

        if (target == null)
        {
            string typed = quickBookBox.Text.Trim();
            if (typed.Length == 0)
                throw new InvalidOperationException("Vui lòng gõ hoặc chọn một đầu sách có sẵn trong danh sách gợi ý.");
            string folded = FoldVietnamese(typed);
            target = allQuickBooks.FirstOrDefault(b =>
                string.Equals(b.Title, typed, StringComparison.CurrentCultureIgnoreCase)
                || string.Equals(b.DisplayText, typed, StringComparison.CurrentCultureIgnoreCase)
                || b.BookId.ToString() == typed)
                ?? allQuickBooks.FirstOrDefault(b => FoldVietnamese(b.Title).StartsWith(folded, StringComparison.Ordinal))
                ?? allQuickBooks.FirstOrDefault(b => b.SearchKey.Contains(folded, StringComparison.Ordinal));
            if (target == null)
                throw new InvalidOperationException($"Không tìm thấy đầu sách khớp “{typed}” trong danh mục có sẵn.");
        }

        int bookId = target.BookId;
        string title = target.Title;
        int addQty = (int)quickQty.Value;
        bool duplicateTitleInDb = allQuickBooks
            .Count(b => string.Equals(b.Title, title, StringComparison.CurrentCultureIgnoreCase)) > 1;
        string keyToInsert = duplicateTitleInDb ? bookId.ToString() : title;

        suggestionList.Visible = false;
        if (!lines.EndEdit()) return;
        foreach (DataGridViewRow row in lines.Rows)
        {
            if (row.IsNewRow) continue;
            string cellVal = row.Cells[0].Value?.ToString()?.Trim() ?? "";
            if (string.Equals(cellVal, bookId.ToString(), StringComparison.OrdinalIgnoreCase)
                || (!duplicateTitleInDb && string.Equals(cellVal, title, StringComparison.CurrentCultureIgnoreCase)))
            {
                int currentQty = int.TryParse(row.Cells[1].Value?.ToString()?.Trim(), out int q) && q > 0 ? q : 0;
                row.Cells[1].Value = (currentQty + addQty).ToString();
                ResetQuickBookInput();
                ValidateLines();
                return;
            }
        }

        lines.Rows.Add(keyToInsert, addQty.ToString());
        ResetQuickBookInput();
        ValidateLines();
    }

    void ResetQuickBookInput()
    {
        quickQty.Value = 1;
        selectedQuickBookId = null;
        suppressSuggestionUpdate = true;
        quickBookBox.Text = "";
        suppressSuggestionUpdate = false;
        suggestionList.Visible = false;
    }

    void LoadLocations(int? selectLocationId)
    {
        var table = database.ListActiveLocations();
        var items = new[] { new { Id = (object)DBNull.Value, Text = "— Chưa gán vị trí kệ —" } }
            .Concat(table.Rows.Cast<DataRow>().Select(r => new
            {
                Id = (object)r.Field<int>("LocationId"),
                Text = r.Field<string>("DisplayText") ?? r.Field<string>("LocationName")!
            }))
            .ToList();
        locationPicker.BindingContext = new BindingContext();
        locationPicker.DataSource = items;
        if (selectLocationId.HasValue && items.Any(x => x.Id is int id && id == selectLocationId.Value))
            locationPicker.SelectedValue = selectLocationId.Value;
        else
            locationPicker.SelectedValue = DBNull.Value;
    }

    void CreateQuickLocation()
    {
        using var dialog = ModernTheme.CreateDialog("Thêm nhanh vị trí kệ lưu trữ", 480, 390);
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(22, 14, 22, 10),
            BackColor = ModernTheme.Canvas
        };

        var code = new TextBox { Dock = DockStyle.Top, PlaceholderText = "VD: K-VH01" };
        var name = new TextBox { Dock = DockStyle.Top, PlaceholderText = "VD: Kệ Văn học Việt Nam" };
        var floor = new TextBox { Dock = DockStyle.Top, PlaceholderText = "VD: 2" };
        var room = new TextBox { Dock = DockStyle.Top, PlaceholderText = "VD: Phòng Đọc A" };
        var shelf = new TextBox { Dock = DockStyle.Top, PlaceholderText = "VD: A3" };
        foreach (var tb in new[] { code, name, floor, room, shelf }) ModernTheme.StyleInput(tb);

        var row3 = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 3, Height = 64, Margin = new Padding(0, 6, 0, 0), BackColor = ModernTheme.Canvas };
        row3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        row3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        row3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));

        static Panel Mini(string lbl, Control ctl)
        {
            var p = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 8, 0), BackColor = ModernTheme.Canvas };
            var l = ModernTheme.FieldLabel(lbl);
            l.Dock = DockStyle.Top;
            p.Controls.Add(ctl);
            p.Controls.Add(l);
            return p;
        }
        row3.Controls.Add(Mini("Tầng", floor), 0, 0);
        row3.Controls.Add(Mini("Phòng", room), 1, 0);
        row3.Controls.Add(Mini("Kệ", shelf), 2, 0);

        body.Controls.Add(ModernTheme.FieldLabel("Mã vị trí", true));
        body.Controls.Add(code);
        body.Controls.Add(ModernTheme.FieldLabel("Tên vị trí / khu vực", true));
        body.Controls.Add(name);
        body.Controls.Add(row3);

        int? createdId = null;
        var cancel = ModernTheme.SecondaryButton("Hủy");
        cancel.DialogResult = DialogResult.Cancel;
        var save = ModernTheme.PrimaryButton("Lưu vị trí", 112);
        save.Click += (_, _) =>
        {
            try
            {
                createdId = database.CreateQuickLocation(code.Text, name.Text, floor.Text, room.Text, shelf.Text);
                dialog.DialogResult = DialogResult.OK;
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                MessageBox.Show(dialog, "Mã vị trí này đã tồn tại. Vui lòng nhập mã khác.", "Trùng mã vị trí", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                code.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show(dialog, ex.Message, "Không thể lưu vị trí", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        dialog.Controls.Add(body);
        dialog.Controls.Add(ModernTheme.CreateDialogFooter(save, cancel));
        dialog.AcceptButton = save;
        dialog.CancelButton = cancel;

        if (dialog.ShowDialog(this) == DialogResult.OK && createdId.HasValue)
            LoadLocations(createdId.Value);
    }

    static string NormalizeIsbn(string? s)
        => string.IsNullOrWhiteSpace(s) ? "" : new string(s.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    decimal? ParseOptionalPrice()
    {
        string raw = priceBox.Text.Trim().Replace(",", "").Replace(".", "").Replace(" ", "");
        if (raw.Length == 0) return null;
        if (!decimal.TryParse(raw, out decimal price) || price < 0)
            throw new InvalidOperationException("Giá nhập không hợp lệ (nhập số nguyên dương hoặc để trống).");
        return price;
    }

    void Paste()
    {
        if (!lines.EndEdit()) return;
        var rows = Clipboard.GetText().Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        if (rows.Length == 0) throw new InvalidOperationException("Hãy sao chép 2 cột (Tên/Mã/ISBN và Số cuốn) từ Excel trước.");
        var cells = rows.Select(row => row.Split('\t')).ToArray();
        int malformed = Array.FindIndex(cells, row => row.Length != 2);
        if (malformed >= 0)
            throw new InvalidOperationException($"Dòng {malformed + 1} trong Excel cần có đúng hai cột.");
        foreach (var row in cells) lines.Rows.Add(row[0].Trim(), row[1].Trim());
        ValidateLines();
    }

    sealed record CatalogBook(int Id, string Title, string IsbnKey, bool Active);

    List<ReceivingLine>? ValidateLines()
    {
        if (!lines.EndEdit()) return null;
        var catalog = database.Query("SELECT BookId, Title, ISBN, IsActive FROM dbo.Books").Rows.Cast<DataRow>()
            .Select(row => new CatalogBook(
                row.Field<int>("BookId"),
                row.Field<string>("Title")!.Trim(),
                NormalizeIsbn(row.IsNull("ISBN") ? null : row.Field<string>("ISBN")),
                row.Field<bool>("IsActive")))
            .ToArray();
        var byId = catalog.ToDictionary(book => book.Id);
        var byIsbn = catalog.Where(book => book.IsbnKey.Length >= 8)
            .GroupBy(book => book.IsbnKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var byTitle = catalog.ToLookup(book => book.Title, StringComparer.CurrentCultureIgnoreCase);
        var newTitles = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        var batch = new List<ReceivingLine>();
        DataGridViewRow? firstError = null;
        int invalid = 0;
        long total = 0;

        foreach (DataGridViewRow row in lines.Rows)
        {
            if (row.IsNewRow) continue;
            string input = row.Cells[0].Value?.ToString()?.Trim() ?? "";
            string count = row.Cells[1].Value?.ToString()?.Trim() ?? "";
            row.Cells[2].Value = null;
            row.ErrorText = "";
            if (input.Length == 0 && count.Length == 0) continue;

            string? error = null;
            CatalogBook? book = null;
            bool matchedByIsbn = false;
            int quantity = 0;

            if (input.Length == 0) error = "Nhập tên sách, mã sách hoặc ISBN.";
            else if (!int.TryParse(count, out quantity) || quantity <= 0) error = "Nhập số cuốn lớn hơn 0.";
            else if (input.Length > 300) error = "Tên sách tối đa 300 ký tự.";
            else if (int.TryParse(input, out int id))
            {
                if (!byId.TryGetValue(id, out book)) error = $"Không tìm thấy mã sách {id}.";
            }
            else
            {
                string isbnKey = NormalizeIsbn(input);
                if (isbnKey.Length >= 8 && byIsbn.TryGetValue(isbnKey, out var isbnBook))
                {
                    book = isbnBook;
                    matchedByIsbn = true;
                }
                else
                {
                    var matches = byTitle[input].ToArray();
                    if (matches.Length > 1) error = "Tên bị trùng nhiều đầu sách. Hãy dùng mã sách hoặc ISBN.";
                    else book = matches.SingleOrDefault();
                }
            }

            if (error == null && book is { Active: false }) error = "Đầu sách đã ngừng hoạt động.";
            if (error == null && book == null && !newTitles.Add(input))
                error = "Tựa mới bị lặp. Gộp số cuốn vào một dòng.";
            if (error != null)
            {
                row.ErrorText = error;
                row.Cells[2].Value = error;
                firstError ??= row;
                invalid++;
                continue;
            }

            total += quantity;
            batch.Add(new ReceivingLine(book?.Id, book == null ? input : "", quantity));
            row.Cells[2].Value = book == null
                ? "Sẽ thêm tựa mới"
                : matchedByIsbn
                    ? $"Đã có (ISBN): {book.Title} (mã {book.Id})"
                    : $"Đã có: {book.Title} (mã {book.Id})";
        }

        summary.Text = $"{total} cuốn hợp lệ  ·  {invalid} dòng cần sửa";
        summary.ForeColor = invalid > 0 ? ModernTheme.Danger : ModernTheme.Accent;
        if (firstError != null)
        {
            lines.CurrentCell = firstError.Cells[0];
            return null;
        }
        if (total is < 1 or > 10000) throw new InvalidOperationException("Mỗi đợt nhận từ 1 đến 10.000 cuốn.");
        return batch;
    }

    void Receive()
    {
        decimal? price = ParseOptionalPrice();
        var batch = ValidateLines();
        if (batch == null) return;

        int? locationId = locationPicker.SelectedValue is int locId ? locId : null;
        string locationLabel = locationPicker.Text;
        int total = batch.Sum(line => line.Quantity);
        var newTitles = batch.Where(line => line.BookId == null).Select(line => line.NewTitle).ToList();
        int titlesCount = batch.Select(line => (line.BookId, line.NewTitle)).Distinct().Count();

        string prompt = $"Nhập kho {total} cuốn thuộc {titlesCount} tựa sách?\r\n" +
                        $"• Ngày nhận: {receivedOn.Value:dd/MM/yyyy}\r\n" +
                        $"• Vị trí kệ: {locationLabel}" +
                        (price.HasValue ? $"\r\n• Giá nhập mặc định: {price.Value:N0} VNĐ" : "");
        if (newTitles.Count > 0)
        {
            prompt += $"\r\n\r\nSẽ tạo {newTitles.Count} tựa sách mới:\r\n" + string.Join("\r\n", newTitles.Take(6));
            if (newTitles.Count > 6) prompt += $"\r\n… và {newTitles.Count - 6} tựa khác.";
        }

        if (MessageBox.Show(this, prompt, "Xác nhận nhập kho", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

        var waitlistNotices = database.ReceiveBooks(batch, receivedOn.Value, locationId, price);
        lines.Rows.Clear();
        LoadExistingBooks();
        summary.Text = $"Đã nhập kho {total} cuốn vào {(locationId.HasValue ? locationLabel : "kho (chưa gán kệ)")}. Xem mã vạch trong mục Bản sách.";
        summary.ForeColor = ModernTheme.Accent;

        if (waitlistNotices.Count > 0)
        {
            string details = string.Join("\r\n", waitlistNotices.Select(n => $"• {n.Title} — đang có {n.WaitingCount} lượt Đặt trước"));
            MessageBox.Show(this,
                $"Đã nhập kho {total} cuốn thành công!\r\n\r\n" +
                $"LƯU Ý: Các đầu sách vừa nhập hiện đang có độc giả Đặt trước:\r\n{details}\r\n\r\n" +
                "Hãy vào Lập phiếu mượn → Hàng chờ & Duyệt để duyệt giao sách ngay bằng mã vạch vừa nhập!",
                "Có độc giả đang đặt trước sách vừa nhập!", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    void Run(Action action)
    {
        try { action(); }
        catch (Exception exception) { MessageBox.Show(this, exception.Message, "Nhận sách hàng loạt", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
