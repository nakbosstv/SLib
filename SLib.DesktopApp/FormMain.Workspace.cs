namespace SLib.DesktopApp;

public partial class FormMain
{
    readonly StatusStrip statusBar = new();
    readonly ToolStripStatusLabel sessionLabel = new();
    readonly ToolStripStatusLabel brandStatusLabel = new();
    readonly Panel navigation = new();
    readonly System.Windows.Forms.Timer statusTimer = new() { Interval = 1000 };
    readonly Panel workspace = new() { Dock = DockStyle.Fill, BackColor = ModernTheme.Canvas };
    readonly Dictionary<string, Button> navButtons = new();
    readonly Dictionary<string, Label> sectionLabels = new();
    readonly Dictionary<string, ToolStripMenuItem> dynamicMenuItems = new();
    Label brandSubLabel = null!;
    Button settingsFooterBtn = null!;
    string activeNavKey = "";
    UserControl? currentScreen;

    void ClearWorkspace()
    {
        currentScreen?.Dispose();
        currentScreen = null;
    }

    void ShowWorkspace(UserControl screen)
    {
        workspace.SuspendLayout();
        try
        {
            ClearWorkspace();
            screen.Dock = DockStyle.Fill;
            workspace.Controls.Add(screen);
            currentScreen = screen;
        }
        finally
        {
            workspace.ResumeLayout();
        }
    }

    void SetActiveNav(string key)
    {
        activeNavKey = key;
        foreach (var (navKey, button) in navButtons)
        {
            bool active = navKey == key;
            button.BackColor = active ? ModernTheme.SidebarActive : ModernTheme.SidebarBg;
            button.ForeColor = active ? Color.White : Color.FromArgb(226, 232, 240);
            button.Font = active ? ModernTheme.BodyBoldFont : ModernTheme.BodyFont;
            button.Invalidate();
        }
        if (settingsFooterBtn != null)
        {
            bool active = key == "settings";
            settingsFooterBtn.BackColor = active ? ModernTheme.SidebarActive : ModernTheme.SidebarHover;
            settingsFooterBtn.Font = active ? ModernTheme.BodyBoldFont : ModernTheme.BodyFont;
        }
    }

    void OpenHomeScreen()
    {
        bool TryOpenSelectedHome()
        {
            try
            {
                switch (AppSettings.Current.StartupScreen)
                {
                    case "loans": Open("Phiếu mượn"); break;
                    case "books": Open("Sách"); break;
                    default: DatabaseReport(silentOnError: true); break;
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        if (TryOpenSelectedHome()) return;

        if (!File.Exists(ConnectionFile))
        {
            try
            {
                UseWaitCursor = true;
                if (SqlLibrary.TryAutoSetup(out var autoConn, out _) && !string.IsNullOrEmpty(autoConn))
                {
                    SaveProtectedConnection(autoConn);
                    if (TryOpenSelectedHome()) return;
                }
            }
            finally
            {
                UseWaitCursor = false;
            }
        }

        ShowConnectionEmptyState();
    }

    void ShowConnectionEmptyState()
    {
        SetActiveNav("");
        var view = new UserControl { BackColor = ModernTheme.Canvas, Dock = DockStyle.Fill };
        var card = ModernTheme.CreateCard(new Padding(32));
        card.Size = new Size(560, 310);

        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = ModernTheme.Surface
        };
        stack.Controls.Add(new Label
        {
            Text = AppStrings.T("Thiết lập lần đầu — Sẵn sàng trong 1 phút", "First-Time Setup — Ready in 1 Minute"),
            Font = ModernTheme.PageTitleFont,
            ForeColor = ModernTheme.AccentText,
            AutoSize = true,
            UseMnemonic = false,
            Margin = new Padding(0, 0, 0, 10)
        });
        stack.Controls.Add(new Label
        {
            Text = AppStrings.T(
                "Ứng dụng chưa tìm thấy SQL Server trên máy này.\r\n\r\n" +
                "• Bước 1: Bấm \"Tải Microsoft SQL LocalDB\" bên dưới, cài đặt theo hướng dẫn (Next → Next → Finish).\r\n" +
                "• Bước 2: Quay lại đây và bấm \"Tự động thiết lập lại\" — ứng dụng sẽ tự tạo dữ liệu thư viện mẫu và mở thẳng vào màn hình làm việc.",
                "No local SQL Server instance was detected on this PC.\r\n\r\n" +
                "• Step 1: Click \"Download SQL LocalDB\" below and run the installer (Next → Next → Finish).\r\n" +
                "• Step 2: Return here and click \"Auto-Setup Now\" — SLib will automatically create the database with sample books and launch."),
            Font = ModernTheme.BodyFont,
            ForeColor = ModernTheme.TextSecondary,
            MaximumSize = new Size(490, 0),
            AutoSize = true,
            UseMnemonic = false,
            Margin = new Padding(0, 0, 0, 22)
        });

        var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = true, BackColor = ModernTheme.Surface, Margin = Padding.Empty };

        var autoBtn = ModernTheme.PrimaryButton(AppStrings.T("Tự động thiết lập lại", "Auto-Setup Now"), 168);
        autoBtn.Click += (_, _) =>
        {
            try
            {
                UseWaitCursor = true;
                if (SqlLibrary.TryAutoSetup(out var autoConn, out var summary) && !string.IsNullOrEmpty(autoConn))
                {
                    SaveProtectedConnection(autoConn);
                    MessageBox.Show(this, summary, AppStrings.T("Thiết lập thành công", "Setup Complete"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    OpenHomeScreen();
                }
                else
                {
                    MessageBox.Show(this,
                        AppStrings.T("Vẫn chưa tìm thấy SQL Server / LocalDB trên máy. Hãy hoàn tất Bước 1 hoặc chọn Cấu hình SQL nâng cao.",
                                     "Still no SQL Server / LocalDB found. Please complete Step 1 or use Advanced SQL Config."),
                        AppStrings.T("Chưa tìm thấy SQL Server", "SQL Server Not Found"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            finally
            {
                UseWaitCursor = false;
            }
        };

        var downloadBtn = ModernTheme.SecondaryButton(AppStrings.T("Tải Microsoft SQL LocalDB", "Download SQL LocalDB"), 186);
        downloadBtn.Click += (_, _) =>
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message);
            }
        };

        var manualBtn = ModernTheme.SecondaryButton(AppStrings.T("Cấu hình SQL nâng cao…", "Advanced SQL Config…"), 168);
        manualBtn.Click += (_, _) => ConfigureDatabase();

        actions.Controls.AddRange([autoBtn, downloadBtn, manualBtn]);
        stack.Controls.Add(actions);
        card.Controls.Add(stack);

        view.Controls.Add(card);
        view.Resize += (_, _) =>
        {
            card.Left = Math.Max(20, (view.ClientSize.Width - card.Width) / 2);
            card.Top = Math.Max(20, (view.ClientSize.Height - card.Height) / 2);
        };
        ShowWorkspace(view);
    }

    void ApplyLocalization()
    {
        Text = AppSettings.Current.LibraryName;
        brandSubLabel.Text = AppStrings.T("QUẢN LÝ THƯ VIỆN", "LIBRARY MANAGEMENT");
        brandStatusLabel.Text = AppSettings.Current.LibraryName;
        settingsFooterBtn.Text = AppStrings.T("Cài đặt hệ thống", "Settings");

        mniSytem.Text = AppStrings.T("Hệ thống", "System");
        mniConfig.Text = AppStrings.T("Kết nối SQL Server", "SQL Server Connection");
        mniExit.Text = AppStrings.T("Thoát", "Exit");
        mniDataDictoinnary.Text = AppStrings.T("Danh mục", "Catalog");
        mniPublisher.Text = AppStrings.ScreenTitle("Nhà xuất bản");
        mniAuthor.Text = AppStrings.ScreenTitle("Tác giả");
        mniCategory.Text = AppStrings.ScreenTitle("Thể loại sách");
        mniLanguages.Text = AppStrings.ScreenTitle("Ngôn ngữ");
        mniLocation.Text = AppStrings.ScreenTitle("Nơi lưu trữ sách");
        mniBook.Text = AppStrings.T("Quản lý sách", "Books");
        mniMenber.Text = AppStrings.T("Độc giả", "Members");
        phânLoạiĐộcGiảToolStripMenuItem.Text = AppStrings.ScreenTitle("Phân loại độc giả");
        hồSơĐộcGiáToolStripMenuItem.Text = AppStrings.T("Hồ sơ độc giả", "Member Profiles");
        quảnLýMượnTrảToolStripMenuItem.Text = AppStrings.T("Quản lý mượn trả", "Circulation");
        mniLoanBorow.Text = AppStrings.T("Lập phiếu mượn", "Loan Desk");
        mniLoanPay.Text = AppStrings.T("Nhận trả sách", "Return Desk");
        traCứuDữLiệuToolStripMenuItem.Text = AppStrings.T("Tra cứu dữ liệu", "Lookup");
        mniExtract.Text = AppStrings.T("Tra cứu sách", "Search Books");
        mniExtractMember.Text = AppStrings.T("Tra cứu độc giả", "Search Members");
        báoCáoThốngKêToolStripMenuItem.Text = AppStrings.T("Báo cáo - Thống kê", "Dashboard & Reports");

        if (dynamicMenuItems.TryGetValue("settings", out var sm)) sm.Text = AppStrings.T("Cài đặt", "Settings");
        if (dynamicMenuItems.TryGetValue("books", out var bm)) bm.Text = AppStrings.T("Đầu sách", "Book Titles");
        if (dynamicMenuItems.TryGetValue("receiving", out var rm)) rm.Text = AppStrings.T("Nhận sách hàng loạt", "Batch Receiving");
        if (dynamicMenuItems.TryGetValue("fines", out var fm)) fm.Text = AppStrings.T("Phạt & Đền bù", "Fines & Penalties");
        foreach (var k in new[] { "Bản sách", "Tác giả của sách", "Thể loại của sách", "Chi tiết mượn trả" })
            if (dynamicMenuItems.TryGetValue(k, out var item)) item.Text = AppStrings.ScreenTitle(k);

        sectionLabels["overview"].Text = AppStrings.T("TỔNG QUAN", "OVERVIEW");
        sectionLabels["core"].Text = AppStrings.T("NGHIỆP VỤ CHÍNH", "CIRCULATION");
        sectionLabels["inventory"].Text = AppStrings.T("KHO & CHI TIẾT", "INVENTORY");
        sectionLabels["catalog"].Text = AppStrings.T("DANH MỤC", "CATALOG");

        navButtons["dashboard"].Text = AppStrings.T("Bảng điều khiển", "Dashboard");
        navButtons["Sách"].Text = AppStrings.T("Quản lý đầu sách", "Book Catalog");
        navButtons["receiving"].Text = AppStrings.T("Nhập kho hàng loạt", "Batch Receiving");
        navButtons["Độc giả"].Text = AppStrings.T("Hồ sơ độc giả", "Members");
        navButtons["Phiếu mượn"].Text = AppStrings.T("Lập phiếu mượn", "Loan Desk");
        navButtons["return"].Text = AppStrings.T("Nhận trả sách", "Return Desk");
        navButtons["fines"].Text = AppStrings.T("Phạt & Đền bù", "Fines & Penalties");
        foreach (var k in new[] { "Bản sách", "Tác giả của sách", "Thể loại của sách", "Chi tiết mượn trả",
                                  "Nhà xuất bản", "Tác giả", "Thể loại sách", "Ngôn ngữ", "Nơi lưu trữ sách", "Phân loại độc giả" })
            if (navButtons.TryGetValue(k, out var btn)) btn.Text = AppStrings.ScreenTitle(k);
    }

    void BuildWorkspace()
    {
        Font = ModernTheme.BodyFont;
        BackColor = ModernTheme.Canvas;
        ForeColor = ModernTheme.TextPrimary;

        menuMain.Renderer = new ModernTheme.FlatToolStripRenderer();
        menuMain.BackColor = ModernTheme.Surface;
        menuMain.ForeColor = ModernTheme.TextSecondary;
        menuMain.Font = ModernTheme.BodyFont;
        menuMain.Padding = new Padding(12, 4, 12, 4);

        navigation.Dock = DockStyle.Fill;
        navigation.BackColor = ModernTheme.SidebarBg;
        navigation.Padding = new Padding(12, 16, 12, 12);

        var brand = new Panel
        {
            Dock = DockStyle.Top,
            Height = 66,
            BackColor = ModernTheme.SidebarBg,
            Padding = new Padding(10, 4, 8, 12)
        };
        brand.Paint += (s, e) =>
        {
            if (s is not Panel p) return;
            using var pen = new Pen(ModernTheme.SidebarBorder, 1);
            e.Graphics.DrawLine(pen, 8, p.Height - 1, p.Width - 8, p.Height - 1);
        };
        var brandTitle = new Label
        {
            Text = "SLIB",
            Font = new Font("Segoe UI", 15f, FontStyle.Bold),
            ForeColor = Color.White,
            Dock = DockStyle.Top,
            Height = 28,
            TextAlign = ContentAlignment.BottomLeft
        };
        brandSubLabel = new Label
        {
            Text = "QUẢN LÝ THƯ VIỆN",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = ModernTheme.SidebarSection,
            Dock = DockStyle.Top,
            Height = 22,
            TextAlign = ContentAlignment.TopLeft
        };
        brand.Controls.Add(brandSubLabel);
        brand.Controls.Add(brandTitle);

        var navFooter = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            BackColor = ModernTheme.SidebarBg,
            Padding = new Padding(4, 10, 4, 0)
        };
        navFooter.Paint += (s, e) =>
        {
            if (s is not Panel p) return;
            using var pen = new Pen(ModernTheme.SidebarBorder, 1);
            e.Graphics.DrawLine(pen, 0, 0, p.Width, 0);
        };
        settingsFooterBtn = new Button
        {
            Text = "Cài đặt hệ thống",
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            BackColor = ModernTheme.SidebarHover,
            ForeColor = Color.White,
            Font = ModernTheme.BodyFont,
            Cursor = Cursors.Hand,
            UseMnemonic = false,
            UseVisualStyleBackColor = false
        };
        settingsFooterBtn.FlatAppearance.BorderSize = 1;
        settingsFooterBtn.FlatAppearance.BorderColor = ModernTheme.SidebarBorder;
        settingsFooterBtn.FlatAppearance.MouseOverBackColor = ModernTheme.SidebarActive;
        settingsFooterBtn.FlatAppearance.MouseDownBackColor = ModernTheme.SidebarBg;
        settingsFooterBtn.Click += (_, _) => OpenSettings();
        navFooter.Controls.Add(settingsFooterBtn);

        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = ModernTheme.SidebarBg,
            Padding = new Padding(0, 6, 0, 8)
        };

        void Section(string key, string text)
        {
            var lbl = new Label
            {
                Text = text,
                ForeColor = ModernTheme.SidebarSection,
                Font = ModernTheme.SectionFont,
                AutoSize = false,
                UseMnemonic = false,
                Width = 212,
                Height = 28,
                Padding = new Padding(10, 12, 0, 0),
                Margin = new Padding(0, 4, 0, 2)
            };
            sectionLabels[key] = lbl;
            stack.Controls.Add(lbl);
        }

        void NavItem(string key, string title, Action onClick)
        {
            var button = new Button
            {
                Text = title,
                Width = 212,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = ModernTheme.SidebarBg,
                ForeColor = Color.FromArgb(226, 232, 240),
                Font = ModernTheme.BodyFont,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 8, 0),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 1, 0, 1),
                UseMnemonic = false,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = ModernTheme.SidebarHover;
            button.FlatAppearance.MouseDownBackColor = ModernTheme.SidebarActive;
            button.Paint += (s, e) =>
            {
                if (activeNavKey == key && s is Button b)
                {
                    using var brush = new SolidBrush(ModernTheme.SidebarIndicator);
                    e.Graphics.FillRectangle(brush, 0, 6, 3, b.Height - 12);
                }
            };
            button.Click += (_, _) => onClick();
            navButtons[key] = button;
            stack.Controls.Add(button);
        }

        Section("overview", "TỔNG QUAN");
        NavItem("dashboard", "Bảng điều khiển", () => Report());

        Section("core", "NGHIỆP VỤ CHÍNH");
        NavItem("Sách", "Quản lý đầu sách", () => Open("Sách"));
        NavItem("receiving", "Nhập kho hàng loạt", OpenReceiving);
        NavItem("Độc giả", "Hồ sơ độc giả", () => Open("Độc giả"));
        NavItem("Phiếu mượn", "Lập phiếu mượn", () => Open("Phiếu mượn"));
        NavItem("return", "Nhận trả sách", () => Open("Phiếu mượn", returns: true));
        NavItem("fines", "Phạt & Đền bù", OpenFines);

        var settingsMenuItem = new ToolStripMenuItem("Cài đặt");
        settingsMenuItem.Click += (_, _) => OpenSettings();
        mniSytem.DropDownItems.Insert(0, settingsMenuItem);
        dynamicMenuItems["settings"] = settingsMenuItem;

        var finesMenuItem = new ToolStripMenuItem("Phạt & Đền bù");
        finesMenuItem.Click += (_, _) => OpenFines();
        quảnLýMượnTrảToolStripMenuItem.DropDownItems.Add(finesMenuItem);
        dynamicMenuItems["fines"] = finesMenuItem;

        Section("inventory", "KHO & CHI TIẾT");
        foreach (var title in new[] { "Bản sách", "Tác giả của sách", "Thể loại của sách", "Chi tiết mượn trả" })
        {
            bool readOnly = title == "Chi tiết mượn trả";
            NavItem(title, title, () => Open(title, readOnly));
            var item = new ToolStripMenuItem(title);
            item.Click += (_, _) => Open(title, readOnly);
            mniBook.DropDownItems.Add(item);
            dynamicMenuItems[title] = item;
        }

        Section("catalog", "DANH MỤC");
        foreach (var name in new[] { "Nhà xuất bản", "Tác giả", "Thể loại sách", "Ngôn ngữ", "Nơi lưu trữ sách", "Phân loại độc giả" })
            NavItem(name, name, () => Open(name));

        var booksItem = new ToolStripMenuItem("Đầu sách");
        booksItem.Click += (_, _) => Open("Sách");
        mniBook.DropDownItems.Insert(0, booksItem);
        dynamicMenuItems["books"] = booksItem;

        var receivingItem = new ToolStripMenuItem("Nhận sách hàng loạt");
        receivingItem.Click += (_, _) => OpenReceiving();
        mniBook.DropDownItems.Insert(1, receivingItem);
        dynamicMenuItems["receiving"] = receivingItem;

        navigation.Controls.Add(stack);
        navigation.Controls.Add(brand);
        navigation.Controls.Add(navFooter);

        statusBar.Renderer = new ModernTheme.FlatToolStripRenderer();
        statusBar.BackColor = ModernTheme.Surface;
        statusBar.ForeColor = ModernTheme.TextMuted;
        statusBar.Font = ModernTheme.SmallFont;
        statusBar.Padding = new Padding(12, 3, 12, 3);
        sessionLabel.Spring = true;
        sessionLabel.TextAlign = ContentAlignment.MiddleLeft;
        brandStatusLabel.ForeColor = ModernTheme.TextMuted;
        statusBar.Items.Add(sessionLabel);
        statusBar.Items.Add(brandStatusLabel);

        var shellLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            BackColor = ModernTheme.Canvas
        };
        shellLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 248));
        shellLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shellLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        shellLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shellLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        foreach (var control in new Control[] { navigation, menuMain, workspace, statusBar })
        {
            control.Dock = DockStyle.Fill;
            control.Margin = Padding.Empty;
        }

        shellLayout.SetRowSpan(navigation, 2);
        shellLayout.SetColumnSpan(statusBar, 2);
        shellLayout.Controls.Add(navigation, 0, 0);
        shellLayout.Controls.Add(menuMain, 1, 0);
        shellLayout.Controls.Add(workspace, 1, 1);
        shellLayout.Controls.Add(statusBar, 0, 2);
        Controls.Add(shellLayout);

        void RefreshStatus()
        {
            try
            {
                var dbName = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(database.ConnectionString).InitialCatalog;
                string langTag = AppStrings.IsEnglish ? "EN" : "VI";
                sessionLabel.Text = $"● SQL Server · {dbName}   |   {langTag}   |   {DateTime.Now:dd/MM/yyyy HH:mm:ss}";
            }
            catch
            {
                sessionLabel.Text = $"SQL Server   |   {DateTime.Now:dd/MM/yyyy HH:mm:ss}";
            }
        }
        RefreshStatus();
        statusTimer.Tick += (_, _) => RefreshStatus();
        statusTimer.Start();
        FormClosed += (_, _) => statusTimer.Dispose();
    }
}
