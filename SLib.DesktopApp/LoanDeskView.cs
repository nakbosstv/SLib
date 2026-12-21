using System.Data;

namespace SLib.DesktopApp;

internal sealed class LoanDeskView : UserControl
{
    sealed record CartItem(int? BookCopyId, int BookId, string Barcode, string Title, string Location);

    readonly SqlLibrary db;
    readonly TabControl tabs = new() { Dock = DockStyle.Fill, Font = ModernTheme.BodyFont };
    TabPage holdsTab = null!;

    readonly TextBox barcodeScanBox = new();
    readonly TextBox bookSearch = new();
    readonly CheckBox availableOnly = new() { Text = "Chỉ sách còn sẵn", AutoSize = true, Margin = new Padding(0, 7, 10, 0), ForeColor = ModernTheme.TextPrimary };
    readonly DataGridView catalogGrid = new();
    readonly Panel guideBanner = new() { Dock = DockStyle.Top, Height = 44, Padding = new Padding(12, 8, 12, 8) };
    readonly Label guideText = new() { Dock = DockStyle.Fill, AutoSize = false, UseMnemonic = false, Font = ModernTheme.BodyBoldFont, TextAlign = ContentAlignment.MiddleLeft };
    readonly DataGridView copiesGrid = new();
    readonly Button addToCartBtn = ModernTheme.PrimaryButton("+ Đưa vào giỏ", 116);
    readonly Button holdBookBtn = ModernTheme.SecondaryButton("Giữ suất (15p)", 118);
    readonly Button waitlistBtn = ModernTheme.SecondaryButton("Đặt trước", 96);

    readonly TextBox memberSearch = new();
    readonly ComboBox memberCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
    readonly Label memberMeta = new() { Dock = DockStyle.Top, AutoSize = true, UseMnemonic = false, Font = ModernTheme.SmallFont, ForeColor = ModernTheme.TextSecondary, Padding = new Padding(0, 8, 0, 3) };
    readonly Label memberQuota = new() { Dock = DockStyle.Top, AutoSize = true, UseMnemonic = false, Font = ModernTheme.SmallFont, ForeColor = ModernTheme.TextSecondary, Padding = new Padding(0, 0, 0, 8) };
    readonly Label memberBadge = new() { Dock = DockStyle.Top, AutoSize = true, MinimumSize = new Size(0, 32), UseMnemonic = false, Font = ModernTheme.LabelFont, Padding = new Padding(10, 7, 10, 7) };

    readonly DataGridView cartGrid = new();
    readonly DateTimePicker duePicker = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Dock = DockStyle.Top, Font = ModernTheme.BodyFont };
    readonly TextBox loanNotes = new() { Dock = DockStyle.Top, PlaceholderText = "Ghi chú bàn giao sách (tùy chọn)..." };
    readonly Button confirmLoanBtn = ModernTheme.PrimaryButton("Lập phiếu ngay", 140);
    readonly Button sendToHoldBtn = ModernTheme.SecondaryButton("Đưa vào hàng chờ (15p)", 168);

    readonly TextBox holdsSearch = new();
    readonly CheckBox showAllHolds = new() { Text = "Hiện cả lịch sử", AutoSize = true, Margin = new Padding(0, 7, 10, 0), ForeColor = ModernTheme.TextPrimary };
    readonly DataGridView holdsGrid = new();
    readonly ToolStripStatusLabel holdsStatus = new();
    readonly Button approveHoldBtn = ModernTheme.PrimaryButton("Duyệt lập phiếu mượn", 168);
    readonly Button cancelHoldBtn = ModernTheme.DangerButton("Hủy giữ / Nhả sách", 142);

    readonly TextBox historySearch = new();
    readonly DataGridView historyGrid = new();

    readonly List<CartItem> cart = new();
    DataTable membersTable = new();
    DataRow? selectedMember;
    bool memberEligible;
    int remainingQuota;
    int memberLoanDays = 14;
    HashSet<int> memberActiveBooks = new();

    public LoanDeskView(SqlLibrary db)
    {
        this.db = db;
        BackColor = ModernTheme.Canvas;
        Font = ModernTheme.BodyFont;
        ForeColor = ModernTheme.TextPrimary;

        var header = ModernTheme.CreatePageHeader(
            AppStrings.T("Quầy mượn sách", "Circulation / Loan Desk"),
            AppStrings.T("Quét mã vạch lập phiếu nhanh, chỉ dẫn vị trí kệ và đưa vào hàng chờ tạm giữ để phục vụ liên tục không bị tắc quầy",
                         "Scan barcodes for instant checkout, guide readers to shelf locations, and park pending pickups in the hold queue"));

        sendToHoldBtn.Text = AppStrings.T($"Đưa vào hàng chờ ({AppSettings.Current.DefaultHoldMinutes}p)", $"Hold Queue ({AppSettings.Current.DefaultHoldMinutes}m)");
        holdBookBtn.Text = AppStrings.T($"Giữ suất ({AppSettings.Current.DefaultHoldMinutes}p)", $"Hold ({AppSettings.Current.DefaultHoldMinutes}m)");
        confirmLoanBtn.Text = AppStrings.T("Lập phiếu ngay", "Checkout Now");
        addToCartBtn.Text = AppStrings.T("+ Đưa vào giỏ", "+ Add to Cart");
        waitlistBtn.Text = AppStrings.T("Đặt trước", "Waitlist");
        availableOnly.Text = AppStrings.T("Chỉ sách còn sẵn", "Available only");
        showAllHolds.Text = AppStrings.T("Hiện cả lịch sử", "Show history");
        approveHoldBtn.Text = AppStrings.T("Duyệt lập phiếu mượn", "Approve & Checkout");
        cancelHoldBtn.Text = AppStrings.T("Hủy giữ / Nhả sách", "Cancel Hold");

        var tabHost = new Panel { Dock = DockStyle.Fill, BackColor = ModernTheme.Canvas, Padding = new Padding(20, 10, 20, 14) };
        holdsTab = BuildHoldsTab();
        tabs.TabPages.Add(BuildDeskTab());
        tabs.TabPages.Add(holdsTab);
        tabs.TabPages.Add(BuildHistoryTab());
        tabs.SelectedIndexChanged += (_, _) =>
        {
            if (tabs.SelectedIndex == 0) Run(() => { LoadMembers(memberSearch.Text); LoadCatalog(); RefreshHoldCount(); });
            else if (tabs.SelectedIndex == 1) Run(LoadHolds);
            else if (tabs.SelectedIndex == 2) Run(LoadHistory);
        };
        tabHost.Controls.Add(tabs);

        Controls.Add(tabHost);
        Controls.Add(header);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Run(() =>
        {
            db.EnsureLoanHoldsTable();
            LoadMembers("");
            LoadCatalog();
            RefreshCartGrid();
            RefreshHoldCount();
        });
    }

    TabPage BuildDeskTab()
    {
        var page = new TabPage(AppStrings.T("Quầy mượn & Chỉ dẫn vị trí", "Checkout & Shelf Guide")) { BackColor = ModernTheme.Canvas, Padding = new Padding(0, 8, 0, 0) };
        var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = ModernTheme.Canvas };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

        var leftCol = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = ModernTheme.Canvas, Padding = new Padding(0, 0, 12, 0) };
        leftCol.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        leftCol.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        leftCol.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var scanGroup = ModernTheme.CreateGroupBox(AppStrings.T("Quét / Nhập mã vạch cuốn sách (khi khách cầm sách đến quầy)", "Scan / Enter Copy Barcode (Quick Checkout)"), new Padding(12, 6, 12, 10));
        scanGroup.Dock = DockStyle.Top;
        scanGroup.AutoSize = true;
        scanGroup.Margin = new Padding(0, 0, 0, 8);

        var scanLayout = new TableLayoutPanel { Dock = DockStyle.Top, Height = 38, ColumnCount = 2, BackColor = ModernTheme.Surface, Margin = Padding.Empty };
        scanLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        scanLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        barcodeScanBox.BorderStyle = BorderStyle.FixedSingle;
        barcodeScanBox.BackColor = ModernTheme.Surface;
        barcodeScanBox.ForeColor = ModernTheme.AccentText;
        barcodeScanBox.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        barcodeScanBox.PlaceholderText = AppStrings.T("Quét mã vạch dán trên cuốn sách (hoặc nhập mã VD: SL-001-01) rồi nhấn Enter...", "Scan book copy barcode (e.g. SL-001-01) and press Enter...");
        barcodeScanBox.Dock = DockStyle.Fill;
        barcodeScanBox.Margin = new Padding(0, 3, 10, 3);

        var scanBtn = ModernTheme.PrimaryButton(AppStrings.T("+ Quét / Thêm vào giỏ", "+ Scan to Cart"), 168);
        scanBtn.Height = 34;
        scanBtn.Margin = new Padding(0, 2, 0, 2);

        scanLayout.Controls.Add(barcodeScanBox, 0, 0);
        scanLayout.Controls.Add(scanBtn, 1, 0);

        var scanHelp = new Label
        {
            Text = AppStrings.T("Mỗi cuốn sách vật lý có 1 mã vạch riêng để phân biệt cuốn nào đang ở ai. Quét mã vạch giúp đưa thẳng vào giỏ mượn trong 1 giây.",
                                "Each physical copy has a unique barcode to track who borrowed it. Scanning adds it directly to the checkout cart."),
            Font = ModernTheme.SmallFont,
            ForeColor = ModernTheme.TextMuted,
            Dock = DockStyle.Top,
            AutoSize = true,
            UseMnemonic = false,
            Padding = new Padding(0, 4, 0, 0)
        };
        scanGroup.Controls.Add(scanHelp);
        scanGroup.Controls.Add(scanLayout);

        var catalogCard = ModernTheme.CreateGroupBox(AppStrings.T("1. Tra cứu kho sách (nhấp đúp đầu sách để đưa nhanh vào giỏ)", "1. Search Catalog (Double-click a book title to add to cart)"));
        catalogCard.Dock = DockStyle.Fill;
        catalogCard.Margin = new Padding(0, 0, 0, 8);

        var catBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, BackColor = ModernTheme.Surface, Padding = new Padding(0, 2, 0, 6) };
        var searchBox = ModernTheme.CreateSearchBox(bookSearch, AppStrings.T("Nhập tên sách, tác giả hoặc ISBN...", "Search by title, author or ISBN..."), 280);
        var refreshBtn = ModernTheme.SecondaryButton(AppStrings.T("Làm mới", "Refresh"), 80);
        catBar.Controls.AddRange([searchBox, availableOnly, refreshBtn]);

        ModernTheme.StyleGrid(catalogGrid, fillColumns: true);
        catalogGrid.ReadOnly = true;
        catalogGrid.AllowUserToAddRows = false;
        catalogGrid.AllowUserToDeleteRows = false;
        catalogGrid.MultiSelect = false;
        catalogGrid.SelectionChanged += (_, _) => Run(LoadSelectedBookCopies);
        catalogGrid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Run(AddSelectedBookTitleToCart); };
        catalogGrid.CellFormatting += FormatCatalogCell;

        catalogCard.Controls.Add(catalogGrid);
        catalogCard.Controls.Add(catBar);

        var copiesCard = ModernTheme.CreateGroupBox(AppStrings.T("Chỉ dẫn vị trí kệ & Tra cứu bản sách (không bắt buộc chọn mã vạch)", "Shelf Location & Optional Copy Lookup"));
        copiesCard.Dock = DockStyle.Fill;

        var copyHeader = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = ModernTheme.Surface, Padding = new Padding(0, 0, 0, 4) };
        var copyHint = new Label { Text = AppStrings.T("Đưa đầu sách vào giỏ không cần chọn mã vạch trước", "Add title to cart without picking a barcode"), Font = ModernTheme.SmallFont, ForeColor = ModernTheme.TextMuted, Dock = DockStyle.Left, AutoSize = true, UseMnemonic = false, Padding = new Padding(0, 7, 0, 0) };
        addToCartBtn.Dock = DockStyle.Right;
        addToCartBtn.Margin = Padding.Empty;
        addToCartBtn.Enabled = false;
        addToCartBtn.Click += (_, _) => Run(AddSelectedBookTitleToCart);
        var copyBtnSpacer1 = new Panel { Dock = DockStyle.Right, Width = 6, BackColor = ModernTheme.Surface };
        holdBookBtn.Dock = DockStyle.Right;
        holdBookBtn.Margin = Padding.Empty;
        holdBookBtn.Enabled = false;
        holdBookBtn.Click += (_, _) => Run(HoldSelectedBookTitle);
        var copyBtnSpacer2 = new Panel { Dock = DockStyle.Right, Width = 6, BackColor = ModernTheme.Surface };
        waitlistBtn.Dock = DockStyle.Right;
        waitlistBtn.Margin = Padding.Empty;
        waitlistBtn.Enabled = false;
        waitlistBtn.Click += (_, _) => Run(RegisterWaitlistForSelectedBook);
        copyHeader.Controls.AddRange([addToCartBtn, copyBtnSpacer1, holdBookBtn, copyBtnSpacer2, waitlistBtn, copyHint]);

        guideBanner.BackColor = ModernTheme.AccentSoft;
        guideBanner.Paint += (s, e) =>
        {
            if (s is not Panel p) return;
            using var pen = new Pen(ModernTheme.BorderStrong, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
        };
        guideBanner.SizeChanged += (_, _) => UpdateGuideBannerHeight();
        guideText.ForeColor = ModernTheme.AccentText;
        guideText.Text = AppStrings.T("Chọn một đầu sách ở danh sách trên để xem tồn kho và chỉ dẫn tầng / phòng / kệ.", "Select a book above to view stock and shelf location.");
        guideBanner.Controls.Add(guideText);

        var guideSpacer = new Panel { Dock = DockStyle.Top, Height = 6, BackColor = ModernTheme.Surface };

        ModernTheme.StyleGrid(copiesGrid, fillColumns: true);
        copiesGrid.ReadOnly = true;
        copiesGrid.AllowUserToAddRows = false;
        copiesGrid.AllowUserToDeleteRows = false;
        copiesGrid.MultiSelect = false;
        copiesGrid.SelectionChanged += (_, _) => UpdateAddCopyButtonState();
        copiesGrid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Run(AddSelectedCopyToCart); };
        copiesGrid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && e.ColumnIndex < copiesGrid.Columns.Count)
                ModernTheme.ApplyStatusFormatting(e, copiesGrid.Columns[e.ColumnIndex].Name);
        };

        copiesCard.Controls.Add(copiesGrid);
        copiesCard.Controls.Add(guideSpacer);
        copiesCard.Controls.Add(guideBanner);
        copiesCard.Controls.Add(copyHeader);

        leftCol.Controls.Add(scanGroup, 0, 0);
        leftCol.Controls.Add(catalogCard, 0, 1);
        leftCol.Controls.Add(copiesCard, 0, 2);

        var rightCol = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = ModernTheme.Canvas };
        rightCol.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightCol.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var memberCard = ModernTheme.CreateGroupBox(AppStrings.T("2. Xác thực độc giả", "2. Verify Member"));
        memberCard.Dock = DockStyle.Top;
        memberCard.AutoSize = true;
        memberCard.Margin = new Padding(0, 0, 0, 10);

        var memberStack = new Panel { Dock = DockStyle.Top, AutoSize = true, BackColor = ModernTheme.Surface };
        var mSearchWrap = ModernTheme.CreateSearchBox(memberSearch, AppStrings.T("Tìm mã thẻ, họ tên hoặc SĐT...", "Search card code, name or phone..."), 240);
        mSearchWrap.Dock = DockStyle.Top;
        var mSpacer = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = ModernTheme.Surface };
        ModernTheme.StyleInput(memberCombo);
        memberCombo.DisplayMember = "Text";
        memberCombo.ValueMember = "Id";
        memberCombo.SelectedIndexChanged += (_, _) => Run(UpdateSelectedMember);
        memberBadge.Paint += (s, e) =>
        {
            if (s is not Control c) return;
            using var pen = new Pen(ModernTheme.Border, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, c.Width - 1, c.Height - 1);
        };
        memberStack.SizeChanged += (_, _) => memberBadge.MaximumSize = new Size(Math.Max(160, memberStack.ClientSize.Width - 2), 0);

        memberStack.Controls.Add(memberBadge);
        memberStack.Controls.Add(memberQuota);
        memberStack.Controls.Add(memberMeta);
        memberStack.Controls.Add(memberCombo);
        memberStack.Controls.Add(mSpacer);
        memberStack.Controls.Add(mSearchWrap);
        memberCard.Controls.Add(memberStack);

        var cartCard = ModernTheme.CreateGroupBox(AppStrings.T("3. Giỏ sách mượn & Chốt phiếu", "3. Checkout Cart"));
        cartCard.Dock = DockStyle.Fill;

        var cartHeader = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = ModernTheme.Surface, Padding = new Padding(0, 0, 0, 4) };
        var cartHint = new Label { Text = AppStrings.T("Chọn Lập phiếu ngay hoặc Đưa vào hàng chờ", "Checkout immediately or add to hold queue"), Font = ModernTheme.SmallFont, ForeColor = ModernTheme.TextMuted, Dock = DockStyle.Left, AutoSize = true, UseMnemonic = false, Padding = new Padding(0, 7, 0, 0) };
        var clearBtn = ModernTheme.SecondaryButton(AppStrings.T("Xóa hết", "Clear"), 74);
        clearBtn.Dock = DockStyle.Right;
        clearBtn.Margin = Padding.Empty;
        clearBtn.Click += (_, _) => { cart.Clear(); RefreshCartGrid(); };
        var removeBtn = ModernTheme.DangerButton(AppStrings.T("Bỏ chọn", "Remove"), 76);
        removeBtn.Dock = DockStyle.Right;
        removeBtn.Margin = Padding.Empty;
        removeBtn.Click += (_, _) => RemoveSelectedCartItem();
        var btnSpacer = new Panel { Dock = DockStyle.Right, Width = 6, BackColor = ModernTheme.Surface };
        cartHeader.Controls.AddRange([clearBtn, btnSpacer, removeBtn, cartHint]);

        ModernTheme.StyleGrid(cartGrid, fillColumns: true);
        cartGrid.ReadOnly = true;
        cartGrid.AllowUserToAddRows = false;
        cartGrid.AllowUserToDeleteRows = false;
        cartGrid.MultiSelect = false;

        var checkoutPanel = new TableLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, ColumnCount = 1, BackColor = ModernTheme.Surface, Padding = new Padding(0, 8, 0, 0) };
        ModernTheme.StyleInput(loanNotes);

        var actionsRow = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, Height = 40, Margin = new Padding(0, 10, 0, 0), BackColor = ModernTheme.Surface };
        actionsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        actionsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        sendToHoldBtn.Dock = DockStyle.Fill;
        sendToHoldBtn.Margin = new Padding(0, 0, 6, 0);
        sendToHoldBtn.Click += (_, _) => Run(SendCartToHoldQueue);

        confirmLoanBtn.Dock = DockStyle.Fill;
        confirmLoanBtn.Margin = new Padding(6, 0, 0, 0);
        confirmLoanBtn.Click += (_, _) => Run(ConfirmBorrow);

        actionsRow.Controls.Add(sendToHoldBtn, 0, 0);
        actionsRow.Controls.Add(confirmLoanBtn, 1, 0);

        loanNotes.PlaceholderText = AppStrings.T("Ghi chú bàn giao sách (tùy chọn)...", "Checkout / hold notes (optional)...");
        checkoutPanel.Controls.Add(ModernTheme.FieldLabel(AppStrings.T("Hạn trả dự kiến", "Due Date"), true));
        checkoutPanel.Controls.Add(duePicker);
        checkoutPanel.Controls.Add(ModernTheme.FieldLabel(AppStrings.T("Ghi chú phiếu / hàng chờ", "Loan / Hold Notes")));
        checkoutPanel.Controls.Add(loanNotes);
        checkoutPanel.Controls.Add(actionsRow);

        cartCard.Controls.Add(cartGrid);
        cartCard.Controls.Add(cartHeader);
        cartCard.Controls.Add(checkoutPanel);

        rightCol.Controls.Add(memberCard, 0, 0);
        rightCol.Controls.Add(cartCard, 0, 1);

        split.Controls.Add(leftCol, 0, 0);
        split.Controls.Add(rightCol, 1, 0);
        page.Controls.Add(split);

        barcodeScanBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Run(ScanFromBarcodeBox);
            }
        };
        bookSearch.TextChanged += (_, _) => Run(LoadCatalog);
        bookSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Run(TryScanBarcodeOrSearch);
            }
        };
        availableOnly.CheckedChanged += (_, _) => Run(LoadCatalog);
        scanBtn.Click += (_, _) => Run(ScanFromBarcodeBox);
        refreshBtn.Click += (_, _) => Run(() => { LoadMembers(memberSearch.Text); LoadCatalog(); RefreshHoldCount(); });
        memberSearch.TextChanged += (_, _) => Run(() => LoadMembers(memberSearch.Text));

        return page;
    }

    TabPage BuildHoldsTab()
    {
        var page = new TabPage(AppStrings.T("Hàng chờ & Duyệt", "Hold Queue & Approval")) { BackColor = ModernTheme.Canvas, Padding = new Padding(0, 8, 0, 0) };

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, BackColor = ModernTheme.Canvas, Padding = new Padding(0, 0, 0, 10) };
        bar.Controls.Add(ModernTheme.CreateSearchBox(holdsSearch, AppStrings.T("Tìm mã chờ, độc giả, SĐT, tên sách, mã vạch...", "Search hold code, member, book, barcode..."), 280));
        bar.Controls.Add(showAllHolds);

        var refreshHoldsBtn = ModernTheme.SecondaryButton(AppStrings.T("Làm mới & Nhả quá hạn", "Refresh & Release Expired"), 172);
        approveHoldBtn.Visible = false;
        cancelHoldBtn.Visible = false;
        bar.Controls.AddRange([approveHoldBtn, cancelHoldBtn, refreshHoldsBtn]);

        approveHoldBtn.Click += (_, _) => Run(ApproveSelectedHolds);
        cancelHoldBtn.Click += (_, _) => Run(CancelSelectedHold);
        refreshHoldsBtn.Click += (_, _) => Run(LoadHolds);
        showAllHolds.CheckedChanged += (_, _) => Run(LoadHolds);
        holdsSearch.TextChanged += (_, _) => FilterHolds();

        var hintBar = new Label
        {
            Text = AppStrings.T(
                "Hàng chờ chỉ giữ suất theo đầu sách (không khóa cứng mã vạch). Khi khách mang sách từ kệ về quầy, chọn dòng chờ → Duyệt lập phiếu rồi quét/chọn mã vạch cuốn thực tế khách đang cầm.",
                "Hold queue reserves slots by book title (no fixed copy barcode). When the reader returns from the shelf, approve the hold and scan or pick the actual copy barcode."),
            Dock = DockStyle.Top,
            AutoSize = true,
            UseMnemonic = false,
            Font = ModernTheme.SmallFont,
            ForeColor = ModernTheme.TextSecondary,
            Padding = new Padding(2, 0, 2, 8)
        };

        var card = ModernTheme.CreateCard(new Padding(1));
        card.Dock = DockStyle.Fill;
        ModernTheme.StyleGrid(holdsGrid, fillColumns: true);
        holdsGrid.ReadOnly = true;
        holdsGrid.AllowUserToAddRows = false;
        holdsGrid.AllowUserToDeleteRows = false;
        holdsGrid.MultiSelect = true;
        holdsGrid.SelectionChanged += (_, _) => UpdateHoldActionVisibility();
        holdsGrid.DataBindingComplete += (_, _) => { holdsGrid.ClearSelection(); UpdateHoldActionVisibility(); };
        holdsGrid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0 && approveHoldBtn.Visible) Run(ApproveSelectedHolds); };
        holdsGrid.CellFormatting += FormatHoldCell;
        card.Controls.Add(holdsGrid);

        var status = new StatusStrip
        {
            Renderer = new ModernTheme.FlatToolStripRenderer(),
            BackColor = ModernTheme.Surface,
            ForeColor = ModernTheme.TextMuted,
            Font = ModernTheme.SmallFont
        };
        holdsStatus.ForeColor = ModernTheme.TextMuted;
        status.Items.Add(holdsStatus);

        page.Controls.Add(card);
        page.Controls.Add(hintBar);
        page.Controls.Add(bar);
        page.Controls.Add(status);
        return page;
    }

    TabPage BuildHistoryTab()
    {
        var page = new TabPage(AppStrings.T("Lịch sử phiếu mượn", "Loan History")) { BackColor = ModernTheme.Canvas, Padding = new Padding(0, 8, 0, 0) };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, BackColor = ModernTheme.Canvas, Padding = new Padding(0, 0, 0, 10) };
        bar.Controls.Add(ModernTheme.CreateSearchBox(historySearch, AppStrings.T("Tìm mã phiếu, mã thẻ, tên độc giả...", "Search loan code, member code or name..."), 280));
        var refresh = ModernTheme.SecondaryButton(AppStrings.T("Làm mới", "Refresh"), 86);
        refresh.Click += (_, _) => Run(LoadHistory);
        var export = ModernTheme.SecondaryButton(AppStrings.T("Xuất CSV", "Export CSV"), 88);
        export.Click += (_, _) => Run(ExportHistory);
        bar.Controls.AddRange([refresh, export]);

        var card = ModernTheme.CreateCard(new Padding(1));
        card.Dock = DockStyle.Fill;
        ModernTheme.StyleGrid(historyGrid, fillColumns: true);
        historyGrid.ReadOnly = true;
        historyGrid.AllowUserToAddRows = false;
        historyGrid.AllowUserToDeleteRows = false;
        historyGrid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && e.ColumnIndex < historyGrid.Columns.Count)
                ModernTheme.ApplyStatusFormatting(e, historyGrid.Columns[e.ColumnIndex].Name);
        };
        card.Controls.Add(historyGrid);

        historySearch.TextChanged += (_, _) => FilterHistory();
        page.Controls.Add(card);
        page.Controls.Add(bar);
        return page;
    }

    void RefreshHoldCount()
    {
        int n = db.CountWaitingHolds();
        string baseTitle = AppStrings.T("Hàng chờ & Duyệt", "Hold Queue & Approval");
        holdsTab.Text = n > 0 ? $"{baseTitle} ({n})" : baseTitle;
    }

    void LoadCatalog()
    {
        var table = db.SearchCatalogForDesk(bookSearch.Text, availableOnly.Checked);
        table.Columns.Add("StockDisplay", typeof(string));
        table.Columns.Add("StatusHint", typeof(string));
        foreach (DataRow row in table.Rows)
        {
            bool active = Convert.ToBoolean(row["IsActive"]);
            int avail = Convert.ToInt32(row["AvailableCopies"]);
            int reserved = Convert.ToInt32(row["ReservedCopies"]);
            int pendingHolds = Convert.ToInt32(row["PendingTitleHolds"]);
            int free = Math.Max(0, avail - pendingHolds);
            int totalHeld = reserved + pendingHolds;
            int total = Convert.ToInt32(row["TotalCopies"]);
            int onLoan = Convert.ToInt32(row["OnLoanCopies"]);
            row["StockDisplay"] = $"{free} / {total}";
            if (!active) row["StatusHint"] = "Ngừng lưu hành";
            else if (total == 0) row["StatusHint"] = "Chưa có bản sách";
            else if (free > 0) row["StatusHint"] = totalHeld > 0 ? $"Còn {free} (giữ {totalHeld})" : $"Còn {free} cuốn";
            else if (totalHeld > 0) row["StatusHint"] = $"Đang tạm giữ ({totalHeld})";
            else if (onLoan > 0 && row["NextExpectedReturn"] != DBNull.Value)
                row["StatusHint"] = $"Hết · dự kiến {Convert.ToDateTime(row["NextExpectedReturn"]):dd/MM}";
            else row["StatusHint"] = "Hết sách sẵn sàng";
        }

        catalogGrid.DataSource = table;
        foreach (DataGridViewColumn c in catalogGrid.Columns)
        {
            c.Visible = c.Name is "BookId" or "Title" or "Authors" or "StockDisplay" or "StatusHint";
            c.MinimumWidth = 28;
            c.HeaderText = c.Name switch
            {
                "BookId" => "Mã",
                "Title" => "Tên đầu sách",
                "Authors" => "Tác giả",
                "StockDisplay" => "Sẵn / Tổng",
                "StatusHint" => "Tình trạng kho",
                _ => c.Name
            };
            c.FillWeight = c.Name switch
            {
                "BookId" => 42,
                "Title" => 155,
                "Authors" => 105,
                "StockDisplay" => 72,
                "StatusHint" => 120,
                _ => 80
            };
        }
        LoadSelectedBookCopies();
    }

    void FormatCatalogCell(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.ColumnIndex >= catalogGrid.Columns.Count) return;
        if (catalogGrid.Columns[e.ColumnIndex].Name != "StatusHint" || e.Value == null || e.CellStyle == null) return;
        string s = e.Value.ToString() ?? "";
        e.CellStyle.Font = ModernTheme.LabelFont;
        if (s.StartsWith("Còn ")) e.CellStyle.ForeColor = ModernTheme.Accent;
        else if (s.StartsWith("Đang tạm giữ") || s.StartsWith("Hết")) e.CellStyle.ForeColor = ModernTheme.Warning;
        else e.CellStyle.ForeColor = ModernTheme.TextMuted;
    }

    void LoadSelectedBookCopies()
    {
        if (catalogGrid.SelectedRows.Count != 1 || catalogGrid.SelectedRows[0].DataBoundItem is not DataRowView drv)
        {
            copiesGrid.DataSource = null;
            SetGuideBanner(ModernTheme.AccentSoft, ModernTheme.AccentText, "Chọn một đầu sách để xem tồn kho và chỉ dẫn tầng / phòng / kệ.");
            addToCartBtn.Enabled = false;
            holdBookBtn.Enabled = false;
            waitlistBtn.Enabled = false;
            return;
        }

        var bookRow = drv.Row;
        int bookId = Convert.ToInt32(bookRow["BookId"]);
        bool active = Convert.ToBoolean(bookRow["IsActive"]);
        int avail = Convert.ToInt32(bookRow["AvailableCopies"]);
        int reserved = Convert.ToInt32(bookRow["ReservedCopies"]);
        int pendingHolds = Convert.ToInt32(bookRow["PendingTitleHolds"]);
        int free = Math.Max(0, avail - pendingHolds);
        int totalHeld = reserved + pendingHolds;
        int total = Convert.ToInt32(bookRow["TotalCopies"]);
        int onLoan = Convert.ToInt32(bookRow["OnLoanCopies"]);
        string locs = bookRow["AvailableLocations"]?.ToString() ?? "";

        addToCartBtn.Enabled = active && free > 0;
        holdBookBtn.Enabled = active && free > 0;
        waitlistBtn.Enabled = active && free == 0 && (onLoan > 0 || totalHeld > 0);

        if (!active)
            SetGuideBanner(ModernTheme.DangerSoft, ModernTheme.Danger, "Đầu sách này đã ngừng lưu hành — không thể cho mượn.");
        else if (total == 0)
            SetGuideBanner(ModernTheme.SurfaceMuted, ModernTheme.TextSecondary, "Đầu sách chưa có bản sách vật lý nào trong kho. Vào mục Nhập kho hàng loạt hoặc Bản sách để thêm.");
        else if (free > 0)
        {
            string extra = totalHeld > 0 ? $" (ngoài ra có {totalHeld} suất đang giữ trong Hàng chờ)" : "";
            if (locs == "Chưa gán vị trí kệ")
                SetGuideBanner(ModernTheme.AccentSoft, ModernTheme.AccentText, $"Còn {free} suất sẵn sàng{extra} nhưng chưa gán vị trí kệ — kiểm tra bàn phân loại hoặc gán vị trí trong mục Bản sách.");
            else
                SetGuideBanner(ModernTheme.AccentSoft, ModernTheme.AccentText, $"Chỉ dẫn vị trí: Còn {free} suất sẵn sàng tại → {locs}{extra} · Khách có thể lấy cuốn bất kỳ trên kệ.");
        }
        else if (totalHeld > 0)
            SetGuideBanner(ModernTheme.AccentSoft, ModernTheme.Warning, $"Tạm hết suất tự do — có {totalHeld} suất đang được tạm giữ chờ lấy trong Hàng chờ (tự nhả nếu quá hạn). Bạn có thể bấm Đặt trước.");
        else if (onLoan > 0 && bookRow["NextExpectedReturn"] != DBNull.Value)
            SetGuideBanner(ModernTheme.AccentSoft, ModernTheme.Warning, $"Tạm hết trên kệ ({onLoan} cuốn đang mượn) — Dự kiến có sách sớm nhất: {Convert.ToDateTime(bookRow["NextExpectedReturn"]):dd/MM/yyyy}. Bấm Đặt trước để giữ chỗ khi sách trả về.");
        else
            SetGuideBanner(ModernTheme.SurfaceMuted, ModernTheme.Danger, "Hiện không có bản sách nào đủ điều kiện cho mượn.");

        var copies = db.GetCopiesWithLocation(bookId);
        copiesGrid.DataSource = copies;
        foreach (DataGridViewColumn c in copiesGrid.Columns)
        {
            c.Visible = c.Name is "Barcode" or "Floor" or "Room" or "Shelf" or "CopyCondition" or "CopyStatus" or "DueAt";
            c.MinimumWidth = 28;
            c.HeaderText = c.Name switch
            {
                "Barcode" => "Mã vạch",
                "Floor" => "Tầng",
                "Room" => "Phòng",
                "Shelf" => "Kệ",
                "CopyCondition" => "Tình trạng",
                "CopyStatus" => "Trạng thái",
                "DueAt" => "Hẹn trả",
                _ => c.Name
            };
            c.FillWeight = c.Name switch
            {
                "Barcode" => 235,
                "Floor" => 52,
                "Room" => 72,
                "Shelf" => 60,
                "CopyCondition" => 74,
                "CopyStatus" => 80,
                "DueAt" => 76,
                _ => 80
            };
        }
        UpdateAddCopyButtonState();
    }

    void SetGuideBanner(Color bg, Color fg, string message)
    {
        guideBanner.BackColor = bg;
        guideText.ForeColor = fg;
        guideText.Text = message;
        UpdateGuideBannerHeight();
    }

    void UpdateGuideBannerHeight()
    {
        int availWidth = Math.Max(200, guideBanner.ClientSize.Width - guideBanner.Padding.Horizontal - 4);
        var measured = TextRenderer.MeasureText(guideText.Text, guideText.Font, new Size(availWidth, int.MaxValue), TextFormatFlags.WordBreak);
        guideBanner.Height = Math.Clamp(measured.Height + guideBanner.Padding.Vertical + 6, 36, 78);
        guideBanner.Invalidate();
    }

    void ScanFromBarcodeBox()
    {
        string input = barcodeScanBox.Text.Trim();
        if (string.IsNullOrEmpty(input))
        {
            barcodeScanBox.Focus();
            throw new Exception("Vui lòng quét hoặc nhập mã vạch dán trên cuốn sách (ví dụ chọn 1 bản sách bên dưới hoặc nhập mã SL-...).");
        }

        var exact = db.FindCopyByBarcode(input);
        if (exact == null)
            throw new Exception($"Không tìm thấy bản sách nào có mã vạch “{input}”. Hãy kiểm tra lại mã dán trên sách.");

        if (exact["CopyStatus"].ToString() == "Reserved")
        {
            if (MessageBox.Show(this,
                $"Bản sách {input} ({exact["Title"]}) hiện đang được TẠM GIỮ trong Hàng chờ.\r\nChuyển sang tab Hàng chờ & Duyệt để duyệt lập phiếu ngay?",
                "Sách đang trong hàng chờ", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                tabs.SelectedTab = holdsTab;
                holdsSearch.Text = input;
                LoadHolds();
            }
            barcodeScanBox.Clear();
            return;
        }

        AddCopyRowToCart(exact);
        barcodeScanBox.Clear();
        barcodeScanBox.Focus();
    }

    void UpdateAddCopyButtonState()
    {
        if (catalogGrid.SelectedRows.Count != 1 || catalogGrid.SelectedRows[0].DataBoundItem is not DataRowView drv)
        {
            addToCartBtn.Enabled = false;
            return;
        }
        var row = drv.Row;
        int avail = Convert.ToInt32(row["AvailableCopies"]);
        int pendingHolds = Convert.ToInt32(row["PendingTitleHolds"]);
        addToCartBtn.Enabled = Convert.ToBoolean(row["IsActive"]) && (avail - pendingHolds) > 0;
    }

    void AddSelectedBookTitleToCart()
    {
        if (catalogGrid.SelectedRows.Count != 1 || catalogGrid.SelectedRows[0].DataBoundItem is not DataRowView drv)
            throw new Exception("Chọn một đầu sách còn sẵn ở danh sách trên để đưa vào giỏ.");
        var row = drv.Row;
        int bookId = Convert.ToInt32(row["BookId"]);
        string title = row["Title"].ToString()!;
        bool active = Convert.ToBoolean(row["IsActive"]);
        int avail = Convert.ToInt32(row["AvailableCopies"]);
        int pendingHolds = Convert.ToInt32(row["PendingTitleHolds"]);
        int free = Math.Max(0, avail - pendingHolds);
        string locs = row["AvailableLocations"]?.ToString() ?? "Chưa gán vị trí kệ";

        if (!active)
            throw new Exception($"Đầu sách “{title}” đã ngừng lưu hành.");
        if (free <= 0)
            throw new Exception($"Đầu sách “{title}” hiện không còn suất trống trên kệ. Bạn có thể bấm Đặt trước.");

        int alreadyInCartForBook = cart.Count(x => x.BookId == bookId);
        if (alreadyInCartForBook >= free)
            throw new Exception($"Đã chọn đủ toàn bộ {free} suất trống hiện có của đầu sách “{title}”.");

        if (alreadyInCartForBook > 0 || memberActiveBooks.Contains(bookId))
        {
            if (MessageBox.Show(this,
                $"Độc giả đang giữ hoặc đã chọn một cuốn của đầu sách “{title}”.\r\nBạn vẫn muốn thêm 1 cuốn nữa vào giỏ?",
                "Cảnh báo trùng đầu sách", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
        }

        if (selectedMember != null && memberEligible && cart.Count >= remainingQuota)
            throw new Exception($"Độc giả chỉ còn hạn mức tối đa {remainingQuota} cuốn (đã trừ sách đang mượn và đang chờ).");

        cart.Add(new CartItem(null, bookId, AppStrings.T("(Bản bất kỳ)", "(Any copy)"), title, locs));
        RefreshCartGrid();
    }

    void TryScanBarcodeOrSearch()
    {
        string input = bookSearch.Text.Trim();
        if (string.IsNullOrEmpty(input)) { LoadCatalog(); return; }

        var exact = db.FindCopyByBarcode(input);
        if (exact == null)
        {
            LoadCatalog();
            return;
        }

        if (exact["CopyStatus"].ToString() == "Reserved")
        {
            if (MessageBox.Show(this,
                $"Bản sách {input} ({exact["Title"]}) hiện đang được TẠM GIỮ trong Hàng chờ.\r\nChuyển sang tab Hàng chờ & Duyệt để duyệt lập phiếu ngay?",
                "Sách đang trong hàng chờ", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                tabs.SelectedTab = holdsTab;
                holdsSearch.Text = input;
                LoadHolds();
            }
            bookSearch.Clear();
            return;
        }

        AddCopyRowToCart(exact);
        bookSearch.Clear();
    }

    void AddSelectedCopyToCart()
    {
        if (copiesGrid.SelectedRows.Count != 1 || copiesGrid.SelectedRows[0].DataBoundItem is not DataRowView drv)
            throw new Exception("Chọn một bản sách sẵn sàng để đưa vào giỏ mượn.");
        AddCopyRowToCart(drv.Row);
    }

    void AddCopyRowToCart(DataRow row)
    {
        int copyId = Convert.ToInt32(row["BookCopyId"]);
        int bookId = Convert.ToInt32(row["BookId"]);
        string barcode = row["Barcode"].ToString()!;
        string title = row["Title"].ToString()!;
        string loc = row["LocationDisplay"]?.ToString() ?? "—";
        string status = row["CopyStatus"].ToString()!;
        string cond = row["CopyCondition"].ToString()!;
        bool bookActive = Convert.ToBoolean(row["BookIsActive"]);

        if (!bookActive)
            throw new Exception($"Đầu sách “{title}” đã ngừng lưu hành.");
        if (status == "OnLoan")
        {
            string who = row["BorrowerName"]?.ToString() ?? "độc giả khác";
            string due = row["DueAt"] != DBNull.Value ? Convert.ToDateTime(row["DueAt"]).ToString("dd/MM/yyyy") : "";
            throw new Exception($"Bản sách {barcode} hiện đang được ghi nhận cho {who} mượn (hạn trả {due}). Hãy kiểm tra lại màn hình Nhận trả sách.");
        }
        if (status == "Reserved")
            throw new Exception($"Bản sách {barcode} đang được tạm giữ trong Hàng chờ & Duyệt.");
        if (status != "Available")
            throw new Exception($"Bản sách {barcode} đang ở trạng thái {status}, không thể cho mượn.");
        if (cond == "Damaged")
            throw new Exception($"Bản sách {barcode} đang ở tình trạng Hư hỏng (Damaged), không thể cho mượn.");
        if (cart.Any(x => x.BookCopyId == copyId))
            throw new Exception($"Bản sách {barcode} đã có trong giỏ mượn.");

        int unboundIndex = cart.FindIndex(x => x.BookId == bookId && x.BookCopyId == null);
        if (unboundIndex >= 0)
        {
            cart[unboundIndex] = new CartItem(copyId, bookId, barcode, title, loc);
            RefreshCartGrid();
            return;
        }

        if (cart.Any(x => x.BookId == bookId) || memberActiveBooks.Contains(bookId))
        {
            if (MessageBox.Show(this,
                $"Độc giả đang giữ hoặc đã chọn một bản khác của đầu sách “{title}”.\r\nBạn có chắc vẫn muốn chọn thêm bản này?",
                "Cảnh báo trùng đầu sách", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
        }

        if (selectedMember != null && memberEligible && cart.Count >= remainingQuota)
            throw new Exception($"Độc giả chỉ còn hạn mức tối đa {remainingQuota} cuốn (đã trừ sách đang mượn và đang chờ).");

        cart.Add(new CartItem(copyId, bookId, barcode, title, loc));
        RefreshCartGrid();
    }

    void RemoveSelectedCartItem()
    {
        if (cartGrid.SelectedRows.Count != 1) return;
        int idx = cartGrid.SelectedRows[0].Index;
        if (idx >= 0 && idx < cart.Count)
        {
            cart.RemoveAt(idx);
            RefreshCartGrid();
        }
    }

    void RefreshCartGrid()
    {
        var t = new DataTable();
        t.Columns.Add("Mã vạch");
        t.Columns.Add("Tên sách");
        t.Columns.Add("Vị trí");
        foreach (var item in cart)
            t.Rows.Add(item.Barcode, item.Title, item.Location);
        cartGrid.DataSource = t;
        foreach (DataGridViewColumn c in cartGrid.Columns)
        {
            c.MinimumWidth = 28;
            c.FillWeight = c.Name switch { "Mã vạch" => 110, "Tên sách" => 145, _ => 115 };
        }
        UpdateConfirmButton();
    }

    void LoadMembers(string keyword)
    {
        int? previousId = memberCombo.SelectedValue as int?;
        membersTable = db.ListMembersForDesk(keyword);
        var items = membersTable.Rows.Cast<DataRow>().Select(r => new
        {
            Id = r.Field<int>("MemberId"),
            Text = $"{r["MemberCode"]} — {r["FullName"]}" + (string.IsNullOrWhiteSpace(r["Phone"].ToString()) ? "" : $" ({r["Phone"]})")
        }).ToList();

        memberCombo.DataSource = items;
        if (previousId.HasValue && items.Any(x => x.Id == previousId.Value))
            memberCombo.SelectedValue = previousId.Value;
        UpdateSelectedMember();
    }

    void UpdateSelectedMember()
    {
        selectedMember = null;
        memberEligible = false;
        remainingQuota = 0;
        memberActiveBooks.Clear();

        if (memberCombo.SelectedValue is not int memberId)
        {
            memberMeta.Text = "Chưa có độc giả nào được chọn.";
            memberQuota.Text = "";
            memberBadge.Text = "Chọn độc giả để kiểm tra điều kiện mượn";
            memberBadge.BackColor = ModernTheme.SurfaceMuted;
            memberBadge.ForeColor = ModernTheme.TextMuted;
            UpdateConfirmButton();
            return;
        }

        selectedMember = membersTable.Rows.Cast<DataRow>().FirstOrDefault(r => r.Field<int>("MemberId") == memberId);
        if (selectedMember == null) return;

        string typeName = selectedMember["TypeName"].ToString()!;
        bool typeActive = Convert.ToBoolean(selectedMember["TypeActive"]);
        string status = selectedMember["MemberStatus"].ToString()!;
        DateTime? expiredAt = selectedMember["ExpiredAt"] == DBNull.Value ? null : Convert.ToDateTime(selectedMember["ExpiredAt"]);
        int max = Convert.ToInt32(selectedMember["MaxActiveLoans"]);
        int active = Convert.ToInt32(selectedMember["ActiveLoans"]);
        int holds = Convert.ToInt32(selectedMember["ActiveHolds"]);
        int overdue = Convert.ToInt32(selectedMember["OverdueLoans"]);
        decimal unpaidFines = Convert.ToDecimal(selectedMember["UnpaidFines"]);
        memberLoanDays = Convert.ToInt32(selectedMember["LoanPeriodDays"]);
        remainingQuota = Math.Max(0, max - active - holds);
        memberActiveBooks = db.GetMemberActiveBookIds(memberId);

        memberMeta.Text = $"Loại: {typeName} ({memberLoanDays} ngày)  ·  Hạn thẻ: {(expiredAt.HasValue ? expiredAt.Value.ToString("dd/MM/yyyy") : "Không giới hạn")}";
        memberQuota.Text = $"Đang mượn: {active}  ·  Đang chờ: {holds} / Tối đa {max}  ·  Quá hạn: {overdue}  ·  Nợ phạt: {unpaidFines:N0} đ";

        duePicker.Value = DateTime.Today.AddDays(Math.Min(memberLoanDays, (duePicker.MaxDate.Date - DateTime.Today).Days));

        string? blockReason = null;
        if (status != "Active") blockReason = AppStrings.T($"Thẻ không hoạt động ({AppStrings.EnumLabel("MemberStatus", status)})", $"Card not active ({status})");
        else if (expiredAt.HasValue && expiredAt.Value.Date < DateTime.Today) blockReason = $"Thẻ đã hết hạn ngày {expiredAt.Value:dd/MM/yyyy} — cần gia hạn";
        else if (!typeActive) blockReason = "Loại độc giả đã ngừng hoạt động";
        else if (overdue > 0) blockReason = $"Đang có {overdue} cuốn quá hạn chưa trả";
        else if (unpaidFines > 0) blockReason = $"Còn nợ tiền phạt {unpaidFines:N0} VNĐ chưa thanh toán";
        else if (remainingQuota <= 0) blockReason = $"Đã hết hạn mức (đang mượn {active}, đang chờ {holds} / tối đa {max})";

        if (blockReason != null)
        {
            memberEligible = false;
            memberBadge.Text = "Không đủ điều kiện: " + blockReason;
            memberBadge.BackColor = ModernTheme.DangerSoft;
            memberBadge.ForeColor = ModernTheme.Danger;
        }
        else
        {
            memberEligible = true;
            memberBadge.Text = $"Đủ điều kiện — còn được mượn / giữ tối đa {remainingQuota} cuốn";
            memberBadge.BackColor = ModernTheme.AccentSoft;
            memberBadge.ForeColor = ModernTheme.AccentText;
        }
        UpdateConfirmButton();
    }

    void UpdateConfirmButton()
    {
        bool ok = memberEligible && cart.Count > 0 && cart.Count <= remainingQuota;
        confirmLoanBtn.Enabled = ok;
        sendToHoldBtn.Enabled = ok;
        confirmLoanBtn.Text = cart.Count > 0 ? AppStrings.T($"Lập phiếu ngay ({cart.Count})", $"Checkout Now ({cart.Count})") : AppStrings.T("Lập phiếu ngay", "Checkout Now");
    }

    void ConfirmBorrow()
    {
        if (selectedMember == null || !memberEligible)
            throw new Exception("Độc giả chưa đủ điều kiện mượn sách.");
        if (cart.Count == 0)
            throw new Exception("Chưa có cuốn sách nào trong giỏ mượn.");

        var resolvedCopyIds = new List<int>();
        var usedCopyIds = new HashSet<int>();
        foreach (var item in cart)
        {
            if (item.BookCopyId is int cid)
            {
                resolvedCopyIds.Add(cid);
                usedCopyIds.Add(cid);
            }
        }

        var unboundItems = cart.Where(x => x.BookCopyId == null).ToList();
        if (unboundItems.Count > 0)
        {
            var picked = ResolveUnboundCartBarcodes(unboundItems, usedCopyIds);
            if (picked == null) return;
            resolvedCopyIds.AddRange(picked);
        }

        int memberId = selectedMember.Field<int>("MemberId");
        string loanCode = db.BorrowMany(memberId, resolvedCopyIds, duePicker.Value, loanNotes.Text);

        MessageBox.Show(this,
            $"Đã lập phiếu mượn {loanCode} thành công!\r\nĐộc giả: {selectedMember["FullName"]}\r\nSố lượng: {cart.Count} cuốn · Hạn trả: {duePicker.Value:dd/MM/yyyy}",
            "Lập phiếu mượn thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);

        cart.Clear();
        loanNotes.Clear();
        RefreshCartGrid();
        LoadMembers(memberSearch.Text);
        LoadCatalog();
        RefreshHoldCount();
    }

    List<int>? ResolveUnboundCartBarcodes(List<CartItem> unboundItems, HashSet<int> alreadyUsedCopyIds)
    {
        int dlgHeight = Math.Clamp(200 + unboundItems.Count * 74, 290, 540);
        using var d = ModernTheme.CreateDialog(
            AppStrings.T("Quét / Chọn mã vạch thực tế trước khi lập phiếu", "Scan / Pick Actual Barcodes for Checkout"),
            560, dlgHeight);
        var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(22, 14, 22, 10), BackColor = ModernTheme.Canvas };
        var stack = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, BackColor = ModernTheme.Canvas };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        stack.Controls.Add(new Label
        {
            Text = AppStrings.T(
                "Các đầu sách bên dưới được thêm nhanh vào giỏ (chưa gắn mã vạch). Quét hoặc chọn đúng mã vạch cuốn thực tế khách đang cầm để lập phiếu:",
                "These titles were added without a fixed barcode. Scan or pick the actual copy barcode for each book:"),
            AutoSize = true,
            MaximumSize = new Size(495, 0),
            ForeColor = ModernTheme.TextPrimary,
            Margin = new Padding(0, 0, 0, 10)
        });

        var inputs = new List<(CartItem Item, Dictionary<string, int> BarcodeMap, ComboBox Combo)>();
        var cache = new Dictionary<int, List<(int CopyId, string Barcode)>>();
        foreach (var item in unboundItems)
        {
            if (!cache.TryGetValue(item.BookId, out var list))
            {
                var ct = db.ListAvailableCopiesForBook(item.BookId);
                list = ct.Rows.Cast<DataRow>()
                    .Select(r => (r.Field<int>("BookCopyId"), r["Barcode"].ToString()!))
                    .Where(x => !alreadyUsedCopyIds.Contains(x.Item1))
                    .ToList();
                cache[item.BookId] = list;
            }
            var map = list.ToDictionary(x => x.Barcode, x => x.CopyId, StringComparer.OrdinalIgnoreCase);
            var cb = new ComboBox
            {
                Dock = DockStyle.Top,
                DropDownStyle = ComboBoxStyle.DropDown,
                AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                AutoCompleteSource = AutoCompleteSource.ListItems
            };
            ModernTheme.StyleInput(cb);
            foreach (var entry in list) cb.Items.Add(entry.Barcode);
            stack.Controls.Add(ModernTheme.FieldLabel($"{item.Title} ({list.Count} bản sẵn sàng)", true));
            stack.Controls.Add(cb);
            inputs.Add((item, map, cb));
        }

        for (int i = 0; i < inputs.Count; i++)
        {
            int idx = i;
            inputs[idx].Combo.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter && idx + 1 < inputs.Count)
                {
                    e.SuppressKeyPress = true;
                    inputs[idx + 1].Combo.Focus();
                    inputs[idx + 1].Combo.SelectAll();
                }
            };
        }

        body.Controls.Add(stack);

        List<int>? result = null;
        var cancel = ModernTheme.SecondaryButton(AppStrings.T("Hủy", "Cancel"));
        cancel.DialogResult = DialogResult.Cancel;
        var ok = ModernTheme.PrimaryButton(AppStrings.T("Xác nhận lập phiếu", "Confirm Checkout"), 156);
        ok.Click += (_, _) =>
        {
            var chosen = new List<int>();
            var chosenSet = new HashSet<int>(alreadyUsedCopyIds);
            foreach (var inp in inputs)
            {
                string bc = inp.Combo.Text.Trim();
                if (string.IsNullOrEmpty(bc))
                {
                    MessageBox.Show(d, $"Vui lòng quét hoặc chọn mã vạch cho cuốn “{inp.Item.Title}”.", "Thiếu mã vạch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    inp.Combo.Focus();
                    return;
                }
                if (!inp.BarcodeMap.TryGetValue(bc, out int cid))
                {
                    MessageBox.Show(d, $"Mã vạch “{bc}” không nằm trong danh sách bản sẵn sàng của đầu sách “{inp.Item.Title}”.", "Sai mã vạch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    inp.Combo.Focus();
                    inp.Combo.SelectAll();
                    return;
                }
                if (!chosenSet.Add(cid))
                {
                    MessageBox.Show(d, $"Mã vạch “{bc}” đang bị chọn trùng cho 2 dòng trong cùng phiếu.", "Trùng mã vạch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    inp.Combo.Focus();
                    return;
                }
                chosen.Add(cid);
            }
            result = chosen;
            d.DialogResult = DialogResult.OK;
        };

        d.Controls.Add(body);
        d.Controls.Add(ModernTheme.CreateDialogFooter(ok, cancel));
        d.AcceptButton = ok;
        d.CancelButton = cancel;
        d.Shown += (_, _) => { if (inputs.Count > 0) inputs[0].Combo.Focus(); };
        return d.ShowDialog(this) == DialogResult.OK ? result : null;
    }

    int? AskHoldMinutesDialog(string summary)
    {
        int holdMinutes = AppSettings.Current.DefaultHoldMinutes;
        using var d = ModernTheme.CreateDialog(AppStrings.T("Đưa vào hàng chờ đi lấy sách", "Add to Pickup Hold Queue"), 470, 260);
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(22, 16, 22, 10), BackColor = ModernTheme.Canvas };
        var mins = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
        ModernTheme.StyleInput(mins);
        mins.Items.AddRange([
            AppStrings.T("15 phút (đi tìm sách tại kệ)", "15 minutes (standard pickup)"),
            AppStrings.T("30 phút (tìm nhiều tầng/kệ)", "30 minutes (multi-floor pickup)"),
            AppStrings.T("60 phút", "60 minutes")
        ]);
        mins.SelectedIndex = holdMinutes switch { 30 => 1, 60 => 2, _ => 0 };

        body.Controls.Add(new Label
        {
            Text = summary,
            AutoSize = true,
            MaximumSize = new Size(415, 0),
            ForeColor = ModernTheme.TextPrimary,
            Margin = new Padding(0, 0, 0, 10)
        });
        body.Controls.Add(ModernTheme.FieldLabel(AppStrings.T("Thời gian giữ suất (tự động nhả nếu quá hạn)", "Hold duration (auto-releases on expiry)"), true));
        body.Controls.Add(mins);

        var cancel = ModernTheme.SecondaryButton(AppStrings.T("Hủy", "Cancel"));
        cancel.DialogResult = DialogResult.Cancel;
        var ok = ModernTheme.PrimaryButton(AppStrings.T("Xác nhận giữ suất", "Confirm Hold"), 142);
        ok.Click += (_, _) =>
        {
            holdMinutes = mins.SelectedIndex switch { 1 => 30, 2 => 60, _ => 15 };
            d.DialogResult = DialogResult.OK;
        };
        d.Controls.Add(body);
        d.Controls.Add(ModernTheme.CreateDialogFooter(ok, cancel));
        d.AcceptButton = ok;
        d.CancelButton = cancel;
        return d.ShowDialog(this) == DialogResult.OK ? holdMinutes : null;
    }

    void HoldSelectedBookTitle()
    {
        if (selectedMember == null || !memberEligible)
            throw new Exception("Chọn độc giả đủ điều kiện ở cột bên phải trước khi giữ suất đi lấy sách.");
        if (catalogGrid.SelectedRows.Count != 1 || catalogGrid.SelectedRows[0].DataBoundItem is not DataRowView drv)
            throw new Exception("Chọn một đầu sách còn sẵn ở danh sách trên để giữ suất đi lấy.");

        var row = drv.Row;
        int bookId = Convert.ToInt32(row["BookId"]);
        string title = row["Title"].ToString()!;
        string locs = row["AvailableLocations"]?.ToString() ?? "Chưa gán vị trí kệ";

        if (memberActiveBooks.Contains(bookId))
        {
            if (MessageBox.Show(this,
                $"Độc giả {selectedMember["FullName"]} hiện đang mượn một cuốn của đầu sách “{title}”.\r\nBạn vẫn muốn giữ thêm 1 suất cho đầu sách này?",
                "Cảnh báo trùng đầu sách", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
        }

        int? holdMinutes = AskHoldMinutesDialog(
            $"Giữ 1 suất đầu sách “{title}” cho độc giả {selectedMember["FullName"]}.\r\n" +
            "Hệ thống chỉ giữ suất theo đầu sách (không khóa cứng mã vạch) — độc giả lấy cuốn bất kỳ trên kệ rồi mang về quầy quét mã vạch!");
        if (holdMinutes == null) return;

        int memberId = selectedMember.Field<int>("MemberId");
        string code = db.CreateTitlePickupHolds(memberId, [bookId], holdMinutes.Value, loanNotes.Text);

        MessageBox.Show(this,
            $"Đã đưa vào Hàng chờ (mã {code}, giữ suất {holdMinutes.Value} phút).\r\n" +
            $"Chỉ dẫn độc giả {selectedMember["FullName"]} đến:\r\n• {title} → {locs}\r\n" +
            "(Lấy 1 cuốn bất kỳ của đầu sách này rồi mang về quầy quét mã vạch lập phiếu!)",
            "Đã giữ suất đi lấy sách", MessageBoxButtons.OK, MessageBoxIcon.Information);

        loanNotes.Clear();
        LoadMembers(memberSearch.Text);
        LoadCatalog();
        RefreshHoldCount();
    }

    void SendCartToHoldQueue()
    {
        if (selectedMember == null || !memberEligible)
            throw new Exception("Độc giả chưa đủ điều kiện để đưa vào hàng chờ.");
        if (cart.Count == 0)
            throw new Exception("Chưa có cuốn sách nào trong giỏ để tạm giữ.");

        int? holdMinutes = AskHoldMinutesDialog(
            $"Giữ {cart.Count} suất theo đầu sách cho độc giả {selectedMember["FullName"]} và giải phóng quầy ngay.\r\n" +
            "Lưu ý: Hàng chờ không khóa cứng mã vạch — khách lấy cuốn bất kỳ cùng đầu sách trên kệ, khi quay lại quầy sẽ quét mã vạch thực tế.");
        if (holdMinutes == null) return;

        int memberId = selectedMember.Field<int>("MemberId");
        string code = db.CreateTitlePickupHolds(memberId, cart.Select(x => x.BookId).ToArray(), holdMinutes.Value, loanNotes.Text);
        string locations = string.Join("\r\n", cart.Select(x => $"• {x.Title} → {x.Location} (lấy bản bất kỳ)"));

        MessageBox.Show(this,
            $"Đã đưa {cart.Count} suất vào Hàng chờ (mã {code}, giữ trong {holdMinutes.Value} phút).\r\nChỉ dẫn độc giả {selectedMember["FullName"]} đi lấy sách:\r\n{locations}\r\n\r\nQuầy đã sẵn sàng phục vụ độc giả tiếp theo!",
            "Đã đưa vào hàng chờ", MessageBoxButtons.OK, MessageBoxIcon.Information);

        cart.Clear();
        loanNotes.Clear();
        memberSearch.Clear();
        RefreshCartGrid();
        LoadMembers("");
        LoadCatalog();
        RefreshHoldCount();
    }

    void RegisterWaitlistForSelectedBook()
    {
        if (selectedMember == null || !memberEligible)
            throw new Exception("Chọn độc giả đủ điều kiện ở cột bên phải trước khi đặt trước.");
        if (catalogGrid.SelectedRows.Count != 1 || catalogGrid.SelectedRows[0].DataBoundItem is not DataRowView drv)
            throw new Exception("Chọn đầu sách đang tạm hết để đặt trước.");

        int bookId = Convert.ToInt32(drv.Row["BookId"]);
        string title = drv.Row["Title"].ToString()!;
        int memberId = selectedMember.Field<int>("MemberId");

        string code = db.CreateWaitlistHold(memberId, bookId, loanNotes.Text);
        MessageBox.Show(this,
            $"Đã đăng ký Đặt trước (mã {code}) cho độc giả {selectedMember["FullName"]} đối với sách “{title}”.\r\nNgay khi sách được trả về quầy, hệ thống sẽ tự động báo giữ lại cho độc giả này.",
            "Đặt trước thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);

        LoadMembers(memberSearch.Text);
        RefreshHoldCount();
    }

    void LoadHolds()
    {
        var table = db.ListActiveHolds(showAllHolds.Checked);
        holdsGrid.DataSource = table;
        foreach (DataGridViewColumn c in holdsGrid.Columns)
        {
            c.Visible = c.Name is not "HoldId" and not "MemberId" and not "BookId" and not "BookCopyId" and not "AssignedBarcode" and not "HoldType" and not "LoanPeriodDays" and not "BookAvailableCount";
            c.MinimumWidth = 28;
            if (c.Name == "HoldStatus") c.HeaderText = "Trạng thái";
            c.FillWeight = c.Name switch
            {
                "Mã chờ" => 100,
                "Mã thẻ" => 65,
                "Độc giả" => 125,
                "Điện thoại" => 88,
                "Tên sách" => 140,
                "Mã vạch giữ" => 115,
                "Vị trí kệ" => 120,
                "Loại chờ" => 85,
                _ => 85
            };
        }
        holdsGrid.ClearSelection();
        FilterHolds();
        RefreshHoldCount();
        UpdateHoldActionVisibility();
    }

    void UpdateHoldActionVisibility()
    {
        var rows = holdsGrid.SelectedRows.Cast<DataGridViewRow>()
            .Select(r => (r.DataBoundItem as DataRowView)?.Row)
            .Where(r => r != null).Cast<DataRow>().ToArray();

        bool canApprove = rows.Length > 0
            && rows.All(r => r["HoldStatus"].ToString() == "Waiting"
                && (r["HoldType"].ToString() == "Pickup" || Convert.ToInt32(r["BookAvailableCount"]) > 0))
            && rows.Select(r => Convert.ToInt32(r["MemberId"])).Distinct().Count() == 1;
        bool canCancel = rows.Length == 1 && rows[0]["HoldStatus"].ToString() == "Waiting";

        approveHoldBtn.Visible = canApprove;
        if (canApprove) approveHoldBtn.Text = rows.Length > 1 ? $"Duyệt lập phiếu ({rows.Length} cuốn)" : "Duyệt lập phiếu mượn";
        cancelHoldBtn.Visible = canCancel;
    }

    void FilterHolds()
    {
        if (holdsGrid.DataSource is not DataTable t) return;
        string q = holdsSearch.Text.Trim();
        var escaped = q.Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
        t.DefaultView.RowFilter = q == "" ? "" : string.Join(" OR ", t.Columns.Cast<DataColumn>().Select(c => $"CONVERT([{c.ColumnName}], 'System.String') LIKE '%{escaped}%'"));
        holdsStatus.Text = $"{t.DefaultView.Count} / {t.Rows.Count} lượt chờ  ·  Chọn dòng đang chờ để hiện nút Duyệt / Hủy giữ";
        UpdateHoldActionVisibility();
    }

    void FormatHoldCell(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.ColumnIndex >= holdsGrid.Columns.Count) return;
        string col = holdsGrid.Columns[e.ColumnIndex].Name;
        if (col == "HoldStatus" && e.Value != null && e.CellStyle != null)
        {
            string s = e.Value.ToString() ?? "";
            e.CellStyle.Font = ModernTheme.LabelFont;
            e.CellStyle.ForeColor = s switch
            {
                "Waiting" => ModernTheme.Accent,
                "Approved" => ModernTheme.Success,
                "Expired" => ModernTheme.Warning,
                _ => ModernTheme.TextMuted
            };
            e.Value = AppStrings.EnumLabel("HoldStatus", s);
            e.FormattingApplied = true;
            return;
        }
        ModernTheme.ApplyStatusFormatting(e, col);
    }

    void ApproveSelectedHolds()
    {
        var rows = holdsGrid.SelectedRows.Cast<DataGridViewRow>()
            .Select(r => (r.DataBoundItem as DataRowView)?.Row)
            .Where(r => r != null).Cast<DataRow>().ToArray();
        if (rows.Length == 0) throw new Exception("Chọn ít nhất một dòng đang chờ lấy sách để duyệt.");
        if (rows.Any(r => r["HoldStatus"].ToString() != "Waiting"))
            throw new Exception("Chỉ có thể duyệt các dòng đang ở trạng thái Waiting.");
        if (rows.Any(r => r["HoldType"].ToString() != "Pickup" && Convert.ToInt32(r["BookAvailableCount"]) <= 0))
            throw new Exception("Dòng Đặt trước (Waitlist) chưa có bản sách nào sẵn sàng — chỉ duyệt được khi có sách trả về hoặc nhập thêm kho.");

        int memberId = Convert.ToInt32(rows[0]["MemberId"]);
        if (rows.Any(r => Convert.ToInt32(r["MemberId"]) != memberId))
            throw new Exception("Vui lòng chỉ chọn các dòng chờ của cùng một độc giả để gom vào 1 phiếu mượn.");

        string readerName = rows[0]["Độc giả"].ToString()!;
        int loanDays = Convert.ToInt32(rows[0]["LoanPeriodDays"]);
        string? note = null;
        DateTime due = DateTime.Today.AddDays(loanDays);
        var approvedItems = new List<(int HoldId, string? ActualBarcode)>();

        int dlgHeight = Math.Clamp(260 + rows.Length * 74, 340, 580);
        using (var d = ModernTheme.CreateDialog(AppStrings.T("Duyệt lập phiếu — Quét / Chọn mã vạch thực tế", "Approve Hold — Scan / Pick Actual Barcodes"), 580, dlgHeight))
        {
            var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(22, 14, 22, 10), BackColor = ModernTheme.Canvas };
            var stack = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, BackColor = ModernTheme.Canvas };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            stack.Controls.Add(new Label
            {
                Text = $"Độc giả: {readerName}  ·  Số cuốn duyệt: {rows.Length}\r\nQuét hoặc chọn đúng mã vạch cuốn sách thực tế khách vừa mang về quầy (bất kỳ bản sẵn sàng nào của đúng đầu sách).",
                AutoSize = true,
                MaximumSize = new Size(515, 0),
                ForeColor = ModernTheme.TextPrimary,
                Margin = new Padding(0, 0, 0, 10)
            });

            var dueCtl = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Value = due, Dock = DockStyle.Top, Font = ModernTheme.BodyFont };
            stack.Controls.Add(ModernTheme.FieldLabel(AppStrings.T("Hạn trả", "Due Date"), true));
            stack.Controls.Add(dueCtl);

            var inputs = new List<(int HoldId, string Title, string AssignedBarcode, ComboBox Combo)>();
            var bookCache = new Dictionary<(int BookId, bool IncludeReserved), List<string>>();

            foreach (var r in rows)
            {
                int holdId = Convert.ToInt32(r["HoldId"]);
                int bookId = Convert.ToInt32(r["BookId"]);
                string title = r["Tên sách"].ToString()!;
                string assigned = r["AssignedBarcode"]?.ToString()?.Trim() ?? "";
                bool includeReserved = !string.IsNullOrEmpty(assigned);

                if (!bookCache.TryGetValue((bookId, includeReserved), out var availBarcodes))
                {
                    var ct = db.ListAvailableCopiesForBook(bookId, includeReserved);
                    availBarcodes = ct.Rows.Cast<DataRow>().Select(x => x["Barcode"].ToString()!).ToList();
                    bookCache[(bookId, includeReserved)] = availBarcodes;
                }

                var cb = new ComboBox
                {
                    Dock = DockStyle.Top,
                    DropDownStyle = ComboBoxStyle.DropDown,
                    AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                    AutoCompleteSource = AutoCompleteSource.ListItems
                };
                ModernTheme.StyleInput(cb);
                if (!string.IsNullOrEmpty(assigned))
                    cb.Items.Add(assigned);
                foreach (var bc in availBarcodes)
                {
                    if (!string.Equals(bc, assigned, StringComparison.OrdinalIgnoreCase))
                        cb.Items.Add(bc);
                }
                if (!string.IsNullOrEmpty(assigned))
                    cb.Text = assigned;

                string lblText = string.IsNullOrEmpty(assigned)
                    ? $"{title} — Quét/chọn mã vạch thực tế ({availBarcodes.Count} bản sẵn sàng)"
                    : $"{title} — Giữ sẵn tại quầy: {assigned} (có thể đổi sang bản khác cùng tựa)";

                stack.Controls.Add(ModernTheme.FieldLabel(lblText, true));
                stack.Controls.Add(cb);
                inputs.Add((holdId, title, assigned, cb));
            }

            for (int i = 0; i < inputs.Count; i++)
            {
                int idx = i;
                inputs[idx].Combo.KeyDown += (_, e) =>
                {
                    if (e.KeyCode == Keys.Enter && idx + 1 < inputs.Count)
                    {
                        e.SuppressKeyPress = true;
                        inputs[idx + 1].Combo.Focus();
                        inputs[idx + 1].Combo.SelectAll();
                    }
                };
            }

            var noteBox = new TextBox { Dock = DockStyle.Top, PlaceholderText = "Ghi chú bàn giao (tùy chọn)..." };
            ModernTheme.StyleInput(noteBox);
            stack.Controls.Add(ModernTheme.FieldLabel("Ghi chú phiếu"));
            stack.Controls.Add(noteBox);

            body.Controls.Add(stack);

            var cancel = ModernTheme.SecondaryButton(AppStrings.T("Hủy", "Cancel"));
            cancel.DialogResult = DialogResult.Cancel;
            var ok = ModernTheme.PrimaryButton(AppStrings.T("Duyệt & Lập phiếu", "Approve & Checkout"), 156);
            ok.Click += (_, _) =>
            {
                var picked = new List<(int HoldId, string? ActualBarcode)>();
                var seenBarcodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var inp in inputs)
                {
                    string bc = inp.Combo.Text.Trim();
                    if (string.IsNullOrEmpty(bc))
                    {
                        MessageBox.Show(d, $"Vui lòng quét hoặc chọn mã vạch thực tế cho cuốn “{inp.Title}”.", "Thiếu mã vạch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        inp.Combo.Focus();
                        return;
                    }
                    if (!seenBarcodes.Add(bc))
                    {
                        MessageBox.Show(d, $"Mã vạch “{bc}” đang bị nhập trùng cho 2 dòng. Vui lòng chọn đúng mã vạch riêng của từng cuốn.", "Trùng mã vạch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        inp.Combo.Focus();
                        return;
                    }
                    picked.Add((inp.HoldId, bc));
                }
                due = dueCtl.Value;
                note = noteBox.Text;
                approvedItems = picked;
                d.DialogResult = DialogResult.OK;
            };
            d.Controls.Add(body);
            d.Controls.Add(ModernTheme.CreateDialogFooter(ok, cancel));
            d.AcceptButton = ok;
            d.CancelButton = cancel;
            d.Shown += (_, _) => { if (inputs.Count > 0) inputs[0].Combo.Focus(); };
            if (d.ShowDialog(this) != DialogResult.OK) return;
        }

        string loanCode = db.ApprovePickupHolds(approvedItems, due, note);
        MessageBox.Show(this, $"Đã duyệt và lập phiếu mượn {loanCode} ({rows.Length} cuốn) cho {readerName}!", "Duyệt thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        LoadHolds();
    }

    void CancelSelectedHold()
    {
        if (holdsGrid.SelectedRows.Count != 1 || holdsGrid.SelectedRows[0].DataBoundItem is not DataRowView drv)
            throw new Exception("Chọn đúng một dòng hàng chờ cần hủy.");
        var row = drv.Row;
        if (row["HoldStatus"].ToString() != "Waiting")
            throw new Exception("Dòng này không còn ở trạng thái Waiting.");

        if (MessageBox.Show(this,
            $"Hủy giữ sách “{row["Tên sách"]}” cho độc giả {row["Độc giả"]} và trả bản sách về kho sẵn sàng?",
            "Xác nhận hủy giữ", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        db.CancelHold(Convert.ToInt32(row["HoldId"]));
        LoadHolds();
    }

    void LoadHistory()
    {
        var table = db.ListLoansSummary();
        historyGrid.DataSource = table;
        foreach (DataGridViewColumn c in historyGrid.Columns)
        {
            c.MinimumWidth = 28;
            if (c.Name == "LoanStatus") c.HeaderText = "Trạng thái phiếu";
            c.FillWeight = c.Name switch
            {
                "Mã phiếu" => 115,
                "Mã thẻ" => 75,
                "Độc giả" => 140,
                "Tổng số cuốn" or "Đang giữ" => 70,
                "Ghi chú" => 130,
                _ => 95
            };
        }
        FilterHistory();
    }

    void FilterHistory()
    {
        if (historyGrid.DataSource is not DataTable t) return;
        string q = historySearch.Text.Trim();
        var escaped = q.Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
        t.DefaultView.RowFilter = q == "" ? "" : string.Join(" OR ", t.Columns.Cast<DataColumn>().Select(c => $"CONVERT([{c.ColumnName}], 'System.String') LIKE '%{escaped}%'"));
    }

    void ExportHistory()
    {
        if (historyGrid.DataSource is not DataTable t) return;
        using var f = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "PhieuMuon.csv" };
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
            MessageBox.Show(this, ex.Message, "Quầy mượn sách", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            UseWaitCursor = false;
        }
    }
}
