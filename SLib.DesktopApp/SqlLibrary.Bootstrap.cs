using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace SLib.DesktopApp;

public sealed partial class SqlLibrary
{
    static string FindScriptPath(string fileName)
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Database", fileName),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Database", fileName))
        };
        foreach (var path in candidates)
            if (File.Exists(path)) return path;
        throw new FileNotFoundException($"Không tìm thấy script SQL: Database/{fileName}");
    }

    public static bool TryAutoSetup(out string? workingConnectionString, out string? summary)
    {
        workingConnectionString = null;
        summary = null;

        string[] candidates = [@"(localdb)\MSSQLLocalDB", @".\SQLEXPRESS", "."];
        foreach (string server in candidates)
        {
            var target = new SqlConnectionStringBuilder
            {
                DataSource = server,
                InitialCatalog = "LibraryManagementDB",
                IntegratedSecurity = true,
                TrustServerCertificate = true,
                ConnectTimeout = 3
            };

            try
            {
                var probe = new SqlLibrary { ConnectionString = target.ConnectionString };
                probe.Query("SELECT TOP (0) BookId FROM dbo.Books");
                workingConnectionString = target.ConnectionString;
                summary = AppStrings.T($"Đã tự động kết nối tới {server} / LibraryManagementDB.", $"Auto-connected to {server} / LibraryManagementDB.");
                return true;
            }
            catch
            {
            }

            try
            {
                summary = InitializeDatabase(target.ConnectionString, includeDemoData: true);
                workingConnectionString = target.ConnectionString;
                return true;
            }
            catch
            {
            }
        }
        return false;
    }

    public static string InitializeDatabase(string targetConnectionString, bool includeDemoData)
    {
        var targetBuilder = new SqlConnectionStringBuilder(targetConnectionString);
        string dbName = targetBuilder.InitialCatalog.Trim();
        if (string.IsNullOrWhiteSpace(dbName) || !Regex.IsMatch(dbName, @"^[A-Za-z0-9_]+$"))
            throw new ArgumentException("Tên cơ sở dữ liệu chỉ được gồm chữ cái, số và dấu gạch dưới (_).");
        if (dbName.Equals("master", StringComparison.OrdinalIgnoreCase)
            || dbName.Equals("tempdb", StringComparison.OrdinalIgnoreCase)
            || dbName.Equals("model", StringComparison.OrdinalIgnoreCase)
            || dbName.Equals("msdb", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Không được khởi tạo vào database hệ thống của SQL Server.");

        var masterBuilder = new SqlConnectionStringBuilder(targetBuilder.ConnectionString)
        {
            InitialCatalog = "master",
            ConnectTimeout = Math.Max(targetBuilder.ConnectTimeout, 10)
        };

        bool createdDb = false;
        bool createdSchema = false;

        using (var conn = new SqlConnection(masterBuilder.ConnectionString))
        {
            conn.Open();
            using (var checkDb = new SqlCommand("SELECT DB_ID(@name)", conn))
            {
                checkDb.Parameters.AddWithValue("@name", dbName);
                if (checkDb.ExecuteScalar() == DBNull.Value)
                {
                    using var createDb = new SqlCommand($"CREATE DATABASE {Quote(dbName)};", conn);
                    createDb.ExecuteNonQuery();
                    createdDb = true;
                }
            }

            conn.ChangeDatabase(dbName);

            using (var checkBooks = new SqlCommand("SELECT OBJECT_ID('dbo.Books', 'U')", conn))
            {
                if (checkBooks.ExecuteScalar() == DBNull.Value)
                {
                    string setupScript = File.ReadAllText(FindScriptPath("LibraryManagementSystem_Setup.sql"));
                    ExecuteSqlBatches(conn, setupScript, skipDatabaseHeader: true);
                    createdSchema = true;
                }
            }
        }

        var service = new SqlLibrary { ConnectionString = targetBuilder.ConnectionString };
        service.EnsureLoanHoldsTable();
        service.EnsureFinesAndRenewalSchema();

        if (includeDemoData)
        {
            using var conn = new SqlConnection(targetBuilder.ConnectionString);
            conn.Open();
            string seedScript = File.ReadAllText(FindScriptPath("Seed_Demo_Data.sql"));
            ExecuteSqlBatches(conn, seedScript, skipDatabaseHeader: false);
        }

        return AppStrings.T(
            (createdDb ? $"Đã tạo mới database [{dbName}]. " : $"Đã kết nối database [{dbName}]. ") +
            (createdSchema ? "Đã khởi tạo đầy đủ các bảng. " : "Cấu trúc bảng đã sẵn sàng. ") +
            (includeDemoData ? "Đã nạp dữ liệu mẫu (NXB, tác giả, kệ, 10 đầu sách, 30 bản sách và độc giả)." : ""),
            (createdDb ? $"Created database [{dbName}]. " : $"Connected to database [{dbName}]. ") +
            (createdSchema ? "Initialized all tables. " : "Schema verified. ") +
            (includeDemoData ? "Loaded demo data (publishers, authors, shelves, 10 books, 30 copies, and sample members)." : ""));
    }

    static void ExecuteSqlBatches(SqlConnection conn, string script, bool skipDatabaseHeader)
    {
        foreach (var rawBatch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            var batch = rawBatch.Trim();
            if (string.IsNullOrWhiteSpace(batch)) continue;
            if (skipDatabaseHeader && (Regex.IsMatch(batch, @"\bCREATE\s+DATABASE\b", RegexOptions.IgnoreCase)
                                       || Regex.IsMatch(batch, @"^\s*USE\s+\[?\w+\]?\s*;?\s*$", RegexOptions.IgnoreCase)))
                continue;

            using var cmd = new SqlCommand(batch, conn) { CommandTimeout = 60 };
            cmd.ExecuteNonQuery();
        }
    }
}
