namespace SLib.DesktopApp;

public partial class FormMain : Form
{
    public FormMain()
    {
        AppSettings.Load();
        InitializeComponent();
        try
        {
            string exePath = Environment.ProcessPath ?? Application.ExecutablePath;
            if (File.Exists(exePath))
                Icon = Icon.ExtractAssociatedIcon(exePath);
        }
        catch { }
        Text = AppSettings.Current.LibraryName;
        mniExit.Click += (_, _) => Close();
        mniConfig.Click += (_, _) => ConfigureDatabase();
        void Bind(ToolStripMenuItem item, string name, bool read = false, bool returns = false)
            => item.Click += (_, _) => Open(name, read, returns);
        Bind(mniAuthor, "Tác giả");
        Bind(mniCategory, "Thể loại sách");
        Bind(mniLanguages, "Ngôn ngữ");
        Bind(mniLocation, "Nơi lưu trữ sách");
        Bind(phânLoạiĐộcGiảToolStripMenuItem, "Phân loại độc giả");
        Bind(hồSơĐộcGiáToolStripMenuItem, "Độc giả");
        Bind(mniLoanBorow, "Phiếu mượn");
        Bind(mniLoanPay, "Phiếu mượn", returns: true);
        Bind(mniExtract, "Sách", true);
        Bind(mniExtractMember, "Độc giả", true);
        báoCáoThốngKêToolStripMenuItem.Click += (_, _) => Report();
        LoadConnection();
        BuildWorkspace();
        ApplyLocalization();
        Shown += (_, _) =>
        {
            DesktopShortcutHelper.EnsureFirstRunDesktopShortcut();
            OpenHomeScreen();
        };
    }

    void Open(string name, bool read = false, bool returns = false)
    {
        string navKey = returns ? "return" : (read ? "" : name);
        SetActiveNav(navKey);
        if (name == "Phiếu mượn" && !read && !database.IsReader)
        {
            ShowWorkspace(returns ? new ReturnDeskView(database) : new LoanDeskView(database));
            return;
        }
        ShowWorkspace(new DatabaseView(database, name, read, returns));
    }

    void OpenReturnForBarcode(string barcode)
    {
        SetActiveNav("return");
        ShowWorkspace(new ReturnDeskView(database, barcode));
    }

    void OpenReceiving()
    {
        try
        {
            SetActiveNav("receiving");
            ShowWorkspace(new BookReceivingView(database));
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, AppStrings.T("Không thể mở màn hình nhận sách", "Cannot open batch receiving"));
        }
    }

    void OpenFines()
    {
        try
        {
            SetActiveNav("fines");
            ShowWorkspace(new FinesView(database));
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, AppStrings.T("Không thể mở màn hình Phạt & Đền bù", "Cannot open Fines & Penalties"));
        }
    }

    void OpenSettings()
    {
        SetActiveNav("settings");
        ShowWorkspace(new SettingsView(
            database,
            onSettingsChanged: () =>
            {
                ApplyLocalization();
                BeginInvoke(OpenSettings);
            },
            onConfigureSql: ConfigureDatabase));
    }

    void mniPublisher_Click(object? sender, EventArgs e) => Open("Nhà xuất bản");
    void Report() => DatabaseReport();
}
