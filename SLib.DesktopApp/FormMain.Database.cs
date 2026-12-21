using Microsoft.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;

namespace SLib.DesktopApp;

public partial class FormMain
{
    readonly SqlLibrary database = new();
    string ConnectionFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SLib", "sql-connection.dat");

    void SaveProtectedConnection(string connStr)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ConnectionFile)!);
        File.WriteAllBytes(ConnectionFile, ProtectedData.Protect(Encoding.UTF8.GetBytes(connStr), null, DataProtectionScope.CurrentUser));
        database.ConnectionString = connStr;
    }

    void LoadConnection()
    {
        var path = File.Exists(ConnectionFile) ? ConnectionFile : Path.Combine(AppContext.BaseDirectory, "sql-connection.dat");
        if (File.Exists(path))
        {
            try
            {
                database.ConnectionString = Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser));
            }
            catch
            {
                MessageBox.Show(AppStrings.T("Không đọc được cấu hình SQL. Vui lòng cấu hình lại kết nối.", "Could not read saved SQL configuration. Please reconnect."));
            }
        }
    }

    void ConfigureDatabase()
    {
        using var dialog = ModernTheme.CreateDialog(AppStrings.T("Kết nối SQL Server", "SQL Server Connection"), 560, 470);
        var current = new SqlConnectionStringBuilder(database.ConnectionString);

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(24, 16, 24, 10),
            BackColor = ModernTheme.Canvas
        };

        var server = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDown };
        server.Items.AddRange([@".\SQLEXPRESS", @"(localdb)\MSSQLLocalDB", "."]);
        server.Text = string.IsNullOrWhiteSpace(current.DataSource) ? @".\SQLEXPRESS" : current.DataSource;

        var db = new TextBox { Text = string.IsNullOrWhiteSpace(current.InitialCatalog) ? "LibraryManagementDB" : current.InitialCatalog, Dock = DockStyle.Top };
        var windows = new CheckBox
        {
            Text = AppStrings.T("Sử dụng tài khoản Windows (Integrated Security)", "Use Windows Authentication (Integrated Security)"),
            Checked = current.IntegratedSecurity,
            AutoSize = true,
            Margin = new Padding(0, 10, 0, 6)
        };
        var user = new TextBox { Text = current.UserID, Dock = DockStyle.Top };
        var pass = new TextBox { Text = current.Password, UseSystemPasswordChar = true, Dock = DockStyle.Top };
        var remember = new CheckBox
        {
            Text = AppStrings.T("Ghi nhớ cấu hình kết nối (mã hóa DPAPI trên máy này)", "Remember connection (DPAPI encrypted on this PC)"),
            Checked = true,
            AutoSize = true,
            Margin = new Padding(0, 10, 0, 0)
        };
        var hint = new Label
        {
            Text = AppStrings.T(
                "Mẹo: Nếu chạy lần đầu trên máy mới (chưa có database), chọn (localdb)\\MSSQLLocalDB hoặc .\\SQLEXPRESS rồi bấm \"Khởi tạo DB & Dữ liệu mẫu\" — không cần mở SSMS.",
                "Tip: On a fresh machine, pick (localdb)\\MSSQLLocalDB or .\\SQLEXPRESS and click \"Init DB & Demo Data\" — no SSMS required."),
            Font = ModernTheme.SmallFont,
            ForeColor = ModernTheme.TextMuted,
            AutoSize = true,
            MaximumSize = new Size(505, 0),
            Margin = new Padding(0, 10, 0, 0)
        };
        foreach (var input in new Control[] { server, db, user, pass }) ModernTheme.StyleInput(input);

        body.Controls.Add(ModernTheme.FieldLabel(AppStrings.T("Máy chủ SQL Server", "SQL Server Instance"), true));
        body.Controls.Add(server);
        body.Controls.Add(ModernTheme.FieldLabel(AppStrings.T("Tên cơ sở dữ liệu", "Database Name"), true));
        body.Controls.Add(db);
        body.Controls.Add(windows);
        body.Controls.Add(ModernTheme.FieldLabel(AppStrings.T("Tên đăng nhập SQL", "SQL Login")));
        body.Controls.Add(user);
        body.Controls.Add(ModernTheme.FieldLabel(AppStrings.T("Mật khẩu SQL", "SQL Password")));
        body.Controls.Add(pass);
        body.Controls.Add(remember);
        body.Controls.Add(hint);

        void Toggle() { user.Enabled = pass.Enabled = !windows.Checked; }
        windows.CheckedChanged += (_, _) => Toggle();
        Toggle();

        SqlConnectionStringBuilder BuildConnectionString()
        {
            var cs = new SqlConnectionStringBuilder
            {
                DataSource = server.Text.Trim(),
                InitialCatalog = db.Text.Trim(),
                IntegratedSecurity = windows.Checked,
                TrustServerCertificate = true,
                ConnectTimeout = 8
            };
            if (!windows.Checked)
            {
                cs.UserID = user.Text.Trim();
                cs.Password = pass.Text;
            }
            return cs;
        }

        void PersistConnection(string connStr)
        {
            if (remember.Checked)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ConnectionFile)!);
                File.WriteAllBytes(ConnectionFile, ProtectedData.Protect(Encoding.UTF8.GetBytes(connStr), null, DataProtectionScope.CurrentUser));
            }
            else if (File.Exists(ConnectionFile)) File.Delete(ConnectionFile);
            database.ConnectionString = connStr;
            ClearWorkspace();
        }

        var cancel = ModernTheme.SecondaryButton(AppStrings.T("Hủy", "Cancel"));
        cancel.DialogResult = DialogResult.Cancel;

        var initBtn = ModernTheme.SecondaryButton(AppStrings.T("Khởi tạo DB & Dữ liệu mẫu", "Init DB & Demo Data"), 184);
        initBtn.Click += (_, _) =>
        {
            try
            {
                dialog.UseWaitCursor = true;
                var cs = BuildConnectionString();
                string summary = SqlLibrary.InitializeDatabase(cs.ConnectionString, includeDemoData: true);
                PersistConnection(cs.ConnectionString);
                MessageBox.Show(dialog, summary, AppStrings.T("Khởi tạo thành công", "Database Initialized"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                dialog.DialogResult = DialogResult.OK;
            }
            catch (Exception e)
            {
                MessageBox.Show(dialog, AppStrings.T("Khởi tạo thất bại: ", "Initialization failed: ") + e.Message,
                    AppStrings.T("Kết nối SQL Server", "SQL Server Connection"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                dialog.UseWaitCursor = false;
            }
        };

        var test = ModernTheme.PrimaryButton(AppStrings.T("Kết nối và lưu", "Connect & Save"), 136);
        test.Click += (_, _) =>
        {
            try
            {
                dialog.UseWaitCursor = true;
                var cs = BuildConnectionString();
                var candidate = new SqlLibrary { ConnectionString = cs.ConnectionString };
                candidate.Query("SELECT TOP (0) BookId FROM dbo.Books");
                PersistConnection(cs.ConnectionString);
                MessageBox.Show(dialog, AppStrings.T("Kết nối SQL Server thành công.", "Connected to SQL Server successfully."),
                    AppStrings.T("Kết nối SQL Server", "SQL Server Connection"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                dialog.DialogResult = DialogResult.OK;
            }
            catch (Exception e)
            {
                MessageBox.Show(dialog, AppStrings.T("Kết nối thất bại: ", "Connection failed: ") + e.Message,
                    AppStrings.T("Kết nối SQL Server", "SQL Server Connection"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                dialog.UseWaitCursor = false;
            }
        };

        dialog.Controls.Add(body);
        dialog.Controls.Add(ModernTheme.CreateDialogFooter(test, initBtn, cancel));
        dialog.AcceptButton = test;
        dialog.CancelButton = cancel;
        if (dialog.ShowDialog(this) == DialogResult.OK) OpenHomeScreen();
    }

    void DatabaseReport(bool silentOnError = false)
    {
        try
        {
            SetActiveNav("dashboard");
            database.EnsureLoanHoldsTable();
            database.EnsureFinesAndRenewalSchema();
            database.ReleaseExpiredHolds();
            var summary = database.Query("""
                SELECT N'Đầu sách' AS [Chỉ tiêu], COUNT(*) AS [Số lượng] FROM dbo.Books
                UNION ALL SELECT N'Bản sách', COUNT(*) FROM dbo.BookCopies
                UNION ALL SELECT N'Sẵn sàng', COUNT(*) FROM dbo.BookCopies WHERE CopyStatus='Available'
                UNION ALL SELECT N'Độc giả', COUNT(*) FROM dbo.Members
                UNION ALL SELECT N'Đang mượn', COUNT(*) FROM dbo.LoanItems WHERE ItemStatus='Borrowed' AND ReturnedAt IS NULL
                UNION ALL SELECT N'Đang chờ', COUNT(*) FROM dbo.LoanHolds WHERE HoldStatus='Waiting'
                UNION ALL SELECT N'Quá hạn', COUNT(*) FROM dbo.LoanItems WHERE ItemStatus='Borrowed' AND ReturnedAt IS NULL AND DueAt<SYSDATETIME()
                UNION ALL SELECT N'Nợ phạt', COUNT(*) FROM dbo.Fines WHERE FineStatus='Unpaid'
                UNION ALL SELECT N'Đã trả', COUNT(*) FROM dbo.LoanItems WHERE ItemStatus='Returned'
                """);
            var overdue = database.Query("""
                SELECT l.LoanCode AS [Mã phiếu],
                       m.FullName AS [Độc giả],
                       m.Phone AS [Điện thoại],
                       b.Title AS [Sách],
                       c.Barcode AS [Mã vạch],
                       i.DueAt AS [Hạn trả]
                FROM dbo.LoanItems i
                JOIN dbo.Loans l ON i.LoanId = l.LoanId
                JOIN dbo.Members m ON m.MemberId = l.MemberId
                JOIN dbo.BookCopies c ON c.BookCopyId = i.BookCopyId
                JOIN dbo.Books b ON b.BookId = c.BookId
                WHERE i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL AND i.DueAt < SYSDATETIME()
                ORDER BY i.DueAt ASC
                """);
            var topBooks = database.Query("""
                SELECT TOP 10
                    b.Title AS [Tên đầu sách],
                    COALESCE(b.ISBN, '') AS [ISBN],
                    COUNT(i.LoanItemId) AS [Tổng lượt mượn],
                    (SELECT COUNT(*) FROM dbo.BookCopies c2 WHERE c2.BookId = b.BookId AND c2.CopyStatus = 'Available' AND c2.CopyCondition <> 'Damaged') AS [Đang sẵn sàng],
                    (SELECT COUNT(*) FROM dbo.BookCopies c3 WHERE c3.BookId = b.BookId) AS [Tổng bản sách]
                FROM dbo.Books b
                JOIN dbo.BookCopies c ON c.BookId = b.BookId
                JOIN dbo.LoanItems i ON i.BookCopyId = c.BookCopyId
                GROUP BY b.BookId, b.Title, b.ISBN
                ORDER BY COUNT(i.LoanItemId) DESC, b.Title ASC
                """);
            ShowWorkspace(new StatisticsView(
                summary,
                overdue,
                topBooks,
                onOpenBooks: () => Open("Sách"),
                onOpenBorrow: () => Open("Phiếu mượn"),
                onOpenReturn: () => Open("Phiếu mượn", returns: true),
                onOpenReceiving: OpenReceiving,
                onOpenReturnForBarcode: OpenReturnForBarcode));
        }
        catch (Exception e)
        {
            if (silentOnError) throw;
            MessageBox.Show(AppStrings.T("Không thể đọc thống kê. Kiểm tra kết nối SQL Server.\n", "Could not load dashboard. Check SQL Server connection.\n") + e.Message);
        }
    }
}
