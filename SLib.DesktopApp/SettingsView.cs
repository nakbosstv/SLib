using Microsoft.Data.SqlClient;

namespace SLib.DesktopApp;

internal sealed class SettingsView : UserControl
{
    readonly SqlLibrary db;
    readonly Action onSettingsChanged;
    readonly Action onConfigureSql;

    readonly ComboBox languageCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, DisplayMember = "Text", ValueMember = "Key" };
    readonly TextBox libraryNameBox = new() { Dock = DockStyle.Top };
    readonly ComboBox startupCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, DisplayMember = "Text", ValueMember = "Key" };

    readonly NumericUpDown overdueRateBox = new() { Dock = DockStyle.Top, Minimum = 0, Maximum = 1000000, Increment = 1000, ThousandsSeparator = true };
    readonly NumericUpDown damagedRateBox = new() { Dock = DockStyle.Top, Minimum = 0, Maximum = 10000000, Increment = 5000, ThousandsSeparator = true };
    readonly NumericUpDown lostRateBox = new() { Dock = DockStyle.Top, Minimum = 0, Maximum = 10000000, Increment = 10000, ThousandsSeparator = true };
    readonly ComboBox holdMinutesCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, DisplayMember = "Text", ValueMember = "Key" };

    public SettingsView(SqlLibrary db, Action onSettingsChanged, Action onConfigureSql)
    {
        this.db = db;
        this.onSettingsChanged = onSettingsChanged;
        this.onConfigureSql = onConfigureSql;

        BackColor = ModernTheme.Canvas;
        Font = ModernTheme.BodyFont;
        ForeColor = ModernTheme.TextPrimary;

        var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = Padding.Empty };
        var resetBtn = ModernTheme.SecondaryButton(AppStrings.T("Khôi phục mặc định", "Reset Defaults"), 136);
        var saveBtn = ModernTheme.PrimaryButton(AppStrings.T("Lưu cài đặt", "Save Settings"), 124);
        resetBtn.Click += (_, _) => ResetSettings();
        saveBtn.Click += (_, _) => SaveSettings();
        actions.Controls.AddRange([resetBtn, saveBtn]);

        var header = ModernTheme.CreatePageHeader(
            AppStrings.T("Cài đặt hệ thống", "System Settings"),
            AppStrings.T("Tùy chỉnh ngôn ngữ hiển thị (Tiếng Việt / English), màn hình mở đầu, định mức phạt và kết nối SQL Server",
                         "Configure display language (Vietnamese / English), startup screen, circulation policy and SQL Server connection"),
            actions);

        var scrollHost = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = ModernTheme.Canvas, Padding = new Padding(20, 14, 20, 20) };
        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            BackColor = ModernTheme.Canvas,
            MaximumSize = new Size(920, 0)
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var groupUi = ModernTheme.CreateGroupBox(AppStrings.T("1. Ngôn ngữ & Giao diện", "1. Language & Interface"));
        groupUi.Dock = DockStyle.Top;
        groupUi.AutoSize = true;
        groupUi.Margin = new Padding(0, 0, 0, 14);

        var uiGrid = CreateTwoColGrid();
        ModernTheme.StyleInput(languageCombo);
        ModernTheme.StyleInput(libraryNameBox);
        ModernTheme.StyleInput(startupCombo);

        languageCombo.BindingContext = new BindingContext();
        languageCombo.DataSource = new[]
        {
            new { Key = "vi", Text = "Tiếng Việt (Vietnamese)" },
            new { Key = "en", Text = "English (Tiếng Anh)" }
        };

        startupCombo.BindingContext = new BindingContext();
        startupCombo.DataSource = new[]
        {
            new { Key = "dashboard", Text = AppStrings.T("Bảng điều khiển (Dashboard)", "Dashboard Overview") },
            new { Key = "loans", Text = AppStrings.T("Quầy mượn sách (Loan Desk)", "Circulation / Loan Desk") },
            new { Key = "books", Text = AppStrings.T("Quản lý đầu sách (Books)", "Book Catalog") }
        };

        uiGrid.Controls.Add(Wrap(AppStrings.T("Ngôn ngữ hiển thị", "Display Language"), languageCombo), 0, 0);
        uiGrid.Controls.Add(Wrap(AppStrings.T("Màn hình khi mở ứng dụng", "Startup Screen"), startupCombo), 1, 0);
        var nameField = Wrap(AppStrings.T("Tên thư viện hiển thị trên tiêu đề", "Library Name (Window Title)"), libraryNameBox);
        uiGrid.Controls.Add(nameField, 0, 1);
        uiGrid.SetColumnSpan(nameField, 2);
        groupUi.Controls.Add(uiGrid);

        var groupPolicy = ModernTheme.CreateGroupBox(AppStrings.T("2. Quy định lưu thông & Mức phạt mặc định", "2. Circulation & Fine Policy"));
        groupPolicy.Dock = DockStyle.Top;
        groupPolicy.AutoSize = true;
        groupPolicy.Margin = new Padding(0, 0, 0, 14);

        var policyGrid = CreateTwoColGrid();
        ModernTheme.StyleInput(overdueRateBox);
        ModernTheme.StyleInput(damagedRateBox);
        ModernTheme.StyleInput(lostRateBox);
        ModernTheme.StyleInput(holdMinutesCombo);

        holdMinutesCombo.BindingContext = new BindingContext();
        holdMinutesCombo.DataSource = new[]
        {
            new { Key = 15, Text = AppStrings.T("15 phút (đi tìm sách tại kệ)", "15 minutes (standard shelf pickup)") },
            new { Key = 30, Text = AppStrings.T("30 phút (tìm nhiều tầng/kệ)", "30 minutes (multi-floor pickup)") },
            new { Key = 60, Text = AppStrings.T("60 phút", "60 minutes") }
        };

        policyGrid.Controls.Add(Wrap(AppStrings.T("Phạt trả trễ (VNĐ / ngày)", "Overdue Fine (VND / day)"), overdueRateBox), 0, 0);
        policyGrid.Controls.Add(Wrap(AppStrings.T("Thời gian tạm giữ hàng chờ mặc định", "Default Pickup Hold Duration"), holdMinutesCombo), 1, 0);
        policyGrid.Controls.Add(Wrap(AppStrings.T("Đền bù hư hỏng mặc định (VNĐ)", "Default Damaged Fine (VND)"), damagedRateBox), 0, 1);
        policyGrid.Controls.Add(Wrap(AppStrings.T("Đền bù mất sách mặc định (VNĐ)", "Default Lost Book Fine (VND)"), lostRateBox), 1, 1);
        groupPolicy.Controls.Add(policyGrid);

        var groupSys = ModernTheme.CreateGroupBox(AppStrings.T("3. Cơ sở dữ liệu & Thông tin ứng dụng", "3. Database & About"));
        groupSys.Dock = DockStyle.Top;
        groupSys.AutoSize = true;

        var sysPanel = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, BackColor = ModernTheme.Surface, Padding = new Padding(8, 6, 8, 6) };
        sysPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sysPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        string connSummary;
        try
        {
            var csb = new SqlConnectionStringBuilder(db.ConnectionString);
            string auth = csb.IntegratedSecurity ? "Windows Authentication" : $"SQL Login ({csb.UserID})";
            connSummary = AppStrings.T(
                $"Máy chủ: {csb.DataSource}  ·  Cơ sở dữ liệu: {csb.InitialCatalog}  ·  Xác thực: {auth}\r\nSLib Desktop v2.0 — Hệ thống Quản lý Thư viện (.NET 10 WinForms + SQL Server)",
                $"Server: {csb.DataSource}  ·  Database: {csb.InitialCatalog}  ·  Auth: {auth}\r\nSLib Desktop v2.0 — Integrated Library Management System (.NET 10 WinForms + SQL Server)");
        }
        catch
        {
            connSummary = "SLib Desktop v2.0 — .NET 10 WinForms + SQL Server";
        }

        var connLabel = new Label
        {
            Text = connSummary,
            Font = ModernTheme.SmallFont,
            ForeColor = ModernTheme.TextSecondary,
            AutoSize = true,
            UseMnemonic = false,
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 4, 12, 4)
        };
        var sysButtons = new FlowLayoutPanel { AutoSize = true, WrapContents = true, BackColor = ModernTheme.Surface, Margin = Padding.Empty };
        var backupBtn = ModernTheme.PrimaryButton(AppStrings.T("Sao lưu CSDL (.bak)", "Backup DB (.bak)"), 154);
        backupBtn.Click += (_, _) =>
        {
            using var sfd = new SaveFileDialog
            {
                Filter = "SQL Server Backup (*.bak)|*.bak",
                FileName = $"SLib_Backup_{DateTime.Now:yyyyMMdd_HHmm}.bak"
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                UseWaitCursor = true;
                db.BackupDatabase(sfd.FileName);
                double sizeMb = File.Exists(sfd.FileName) ? Math.Round(new FileInfo(sfd.FileName).Length / (1024d * 1024d), 2) : 0;
                MessageBox.Show(FindForm(),
                    AppStrings.T($"Đã sao lưu cơ sở dữ liệu thành công ({sizeMb:0.##} MB):\r\n{sfd.FileName}", $"Database backed up successfully ({sizeMb:0.##} MB):\r\n{sfd.FileName}"),
                    AppStrings.T("Sao lưu CSDL", "Database Backup"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(FindForm(),
                    AppStrings.T("Không thể sao lưu CSDL (thử lưu vào thư mục công cộng như C:\\Temp hoặc ổ D:\\ nếu SQL Server không có quyền ghi vào thư mục cá nhân):\r\n",
                                 "Backup failed (try saving to a shared path like C:\\Temp if SQL Server lacks write access to your profile folder):\r\n") + ex.Message,
                    AppStrings.T("Lỗi sao lưu", "Backup Error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                UseWaitCursor = false;
            }
        };
        var shortcutBtn = ModernTheme.SecondaryButton(AppStrings.T("Tạo icon ngoài Desktop", "Create Desktop Icon"), 164);
        shortcutBtn.Click += (_, _) =>
        {
            try
            {
                string path = DesktopShortcutHelper.CreateOrUpdateShortcut();
                AppSettings.Current.DesktopShortcutCreated = true;
                AppSettings.Save(AppSettings.Current);
                MessageBox.Show(FindForm(),
                    AppStrings.T($"Đã tạo biểu tượng SLib ngoài màn hình Desktop:\r\n{path}", $"Created SLib shortcut on Desktop:\r\n{path}"),
                    AppStrings.T("Biểu tượng Desktop", "Desktop Shortcut"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(FindForm(), ex.Message, AppStrings.T("Không thể tạo biểu tượng", "Shortcut Error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        var sqlBtn = ModernTheme.SecondaryButton(AppStrings.T("Cấu hình SQL Server…", "Configure SQL Server…"), 164);
        sqlBtn.Click += (_, _) => onConfigureSql();
        sysButtons.Controls.AddRange([backupBtn, shortcutBtn, sqlBtn]);

        sysPanel.Controls.Add(connLabel, 0, 0);
        sysPanel.Controls.Add(sysButtons, 1, 0);
        groupSys.Controls.Add(sysPanel);

        stack.Controls.Add(groupUi, 0, 0);
        stack.Controls.Add(groupPolicy, 0, 1);
        stack.Controls.Add(groupSys, 0, 2);

        scrollHost.Controls.Add(stack);
        Controls.Add(scrollHost);
        Controls.Add(header);

        LoadValues();
    }

    static TableLayoutPanel CreateTwoColGrid()
    {
        var g = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            BackColor = ModernTheme.Surface,
            Padding = new Padding(8, 4, 8, 6)
        };
        g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        return g;
    }

    static Panel Wrap(string label, Control input)
    {
        var p = new Panel { Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(0, 0, 14, 8), BackColor = ModernTheme.Surface };
        var l = ModernTheme.FieldLabel(label);
        l.Dock = DockStyle.Top;
        p.Controls.Add(input);
        p.Controls.Add(l);
        return p;
    }

    void LoadValues()
    {
        var s = AppSettings.Current;
        languageCombo.SelectedValue = s.Language;
        libraryNameBox.Text = s.LibraryName;
        startupCombo.SelectedValue = s.StartupScreen;
        overdueRateBox.Value = Math.Clamp(s.OverdueFinePerDay, overdueRateBox.Minimum, overdueRateBox.Maximum);
        damagedRateBox.Value = Math.Clamp(s.DamagedFineFallback, damagedRateBox.Minimum, damagedRateBox.Maximum);
        lostRateBox.Value = Math.Clamp(s.LostFineFallback, lostRateBox.Minimum, lostRateBox.Maximum);
        holdMinutesCombo.SelectedValue = s.DefaultHoldMinutes;
    }

    void SaveSettings()
    {
        var updated = new AppSettings
        {
            Language = languageCombo.SelectedValue?.ToString() ?? "vi",
            LibraryName = string.IsNullOrWhiteSpace(libraryNameBox.Text) ? "SLib — Quản lý thư viện" : libraryNameBox.Text.Trim(),
            StartupScreen = startupCombo.SelectedValue?.ToString() ?? "dashboard",
            OverdueFinePerDay = overdueRateBox.Value,
            DamagedFineFallback = damagedRateBox.Value,
            LostFineFallback = lostRateBox.Value,
            DefaultHoldMinutes = holdMinutesCombo.SelectedValue is int m ? m : 15,
            DesktopShortcutCreated = AppSettings.Current.DesktopShortcutCreated
        };

        AppSettings.Save(updated);
        var owner = FindForm();
        onSettingsChanged();
        MessageBox.Show(owner,
            AppStrings.T("Đã lưu cài đặt và áp dụng ngay lập tức.", "Settings saved and applied immediately."),
            AppStrings.T("Cài đặt", "Settings"), MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    void ResetSettings()
    {
        if (MessageBox.Show(this,
            AppStrings.T("Khôi phục toàn bộ cài đặt về mặc định ban đầu?", "Reset all settings to factory defaults?"),
            AppStrings.T("Xác nhận", "Confirm"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        AppSettings.ResetDefaults();
        onSettingsChanged();
    }
}
