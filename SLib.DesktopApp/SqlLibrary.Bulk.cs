using Microsoft.Data.SqlClient;
using System.Data;

namespace SLib.DesktopApp;

public sealed partial class SqlLibrary
{
    public static bool SupportsActive(string table) => table is "Authors" or "Publishers" or "Categories" or "Languages" or "Locations" or "MemberTypes" or "Books";

    public int SetActive(string table, IEnumerable<int> identifiers, bool active)
    {
        RequireStaff();
        if (!SupportsActive(table)) throw new InvalidOperationException("Bảng này không có chức năng đổi trạng thái hoạt động.");
        var ids = identifiers.Distinct().ToArray();
        if (ids.Length == 0 || ids.Any(id => id <= 0)) throw new ArgumentException("Vui lòng chọn ít nhất một bản ghi hợp lệ.");
        var schema = Columns(table);
        var keys = schema.Rows.Cast<DataRow>().Where(r => Convert.ToInt32(r["IsKey"]) == 1).ToArray();
        if (keys.Length != 1 || keys[0]["DATA_TYPE"].ToString() != "int" || !schema.Rows.Cast<DataRow>().Any(r => r["COLUMN_NAME"].ToString() == "IsActive"))
            throw new InvalidOperationException("Cấu trúc bảng không hỗ trợ cập nhật trạng thái.");

        using var connection = Connect();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        if (!active && table == "Books")
        {
            using var checkHold = new SqlCommand("""
                IF OBJECT_ID('dbo.LoanHolds', 'U') IS NOT NULL
                    SELECT COUNT(*) FROM dbo.LoanHolds WITH (UPDLOCK, HOLDLOCK) WHERE BookId = @id AND HoldStatus = 'Waiting'
                ELSE SELECT 0;
                """, connection, transaction);
            var p = checkHold.Parameters.Add("@id", SqlDbType.Int);
            foreach (int id in ids)
            {
                p.Value = id;
                int waiting = Convert.ToInt32(checkHold.ExecuteScalar());
                if (waiting > 0)
                    throw new InvalidOperationException($"Không thể ngừng hoạt động đầu sách #{id} vì đang có {waiting} lượt giữ / đặt trước trong Hàng chờ. Hãy xử lý hoặc hủy hàng chờ trước.");
            }
        }

        if (!active && table == "Locations")
        {
            using var checkLoc = new SqlCommand("""
                SELECT COUNT(*) FROM dbo.BookCopies WITH (UPDLOCK, HOLDLOCK)
                WHERE LocationId = @id AND CopyStatus IN ('Available', 'Reserved');
                """, connection, transaction);
            var p = checkLoc.Parameters.Add("@id", SqlDbType.Int);
            foreach (int id in ids)
            {
                p.Value = id;
                int copies = Convert.ToInt32(checkLoc.ExecuteScalar());
                if (copies > 0)
                    throw new InvalidOperationException($"Không thể ngừng hoạt động vị trí kệ #{id} vì vẫn còn {copies} bản sách đang xếp trên kệ này. Hãy chuyển vị trí kệ ở mục Bản sách trước.");
            }
        }

        using var command = new SqlCommand($"UPDATE dbo.{Quote(table)} SET IsActive=@active WHERE {Quote(keys[0]["COLUMN_NAME"].ToString()!)}=@id", connection, transaction);
        command.Parameters.Add("@active", SqlDbType.Bit).Value = active;
        var idParameter = command.Parameters.Add("@id", SqlDbType.Int);
        foreach (var id in ids)
        {
            idParameter.Value = id;
            if (command.ExecuteNonQuery() != 1) throw new InvalidOperationException("Một bản ghi đã bị xóa. Chưa lưu thay đổi nào; hãy làm mới danh sách.");
        }
        transaction.Commit();
        return ids.Length;
    }

    public int BulkAssignLocation(IEnumerable<int> copyIds, int? locationId)
    {
        RequireStaff();
        var ids = copyIds.Distinct().ToArray();
        if (ids.Length == 0 || ids.Any(id => id <= 0))
            throw new ArgumentException("Vui lòng chọn ít nhất một bản sách hợp lệ.");

        using var connection = Connect();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        if (locationId.HasValue)
        {
            using var checkLoc = new SqlCommand("SELECT LocationId FROM dbo.Locations WHERE LocationId = @loc AND IsActive = 1", connection, transaction);
            checkLoc.Parameters.AddWithValue("@loc", locationId.Value);
            if (checkLoc.ExecuteScalar() == null)
                throw new InvalidOperationException("Vị trí kệ đã chọn không tồn tại hoặc đã ngừng hoạt động.");
        }

        using var command = new SqlCommand("UPDATE dbo.BookCopies SET LocationId = @loc WHERE BookCopyId = @id", connection, transaction);
        command.Parameters.Add("@loc", SqlDbType.Int).Value = (object?)locationId ?? DBNull.Value;
        var idParam = command.Parameters.Add("@id", SqlDbType.Int);
        foreach (int id in ids)
        {
            idParam.Value = id;
            if (command.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("Một bản sách đã bị xóa. Chưa lưu thay đổi nào; hãy làm mới danh sách.");
        }

        transaction.Commit();
        return ids.Length;
    }

    public DateTime RenewMemberCard(int memberId, int addYears = 1)
    {
        RequireStaff();
        if (addYears is < 1 or > 10) throw new ArgumentException("Số năm gia hạn phải từ 1 đến 10 năm.");

        using var c = Connect();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        string status;
        DateTime? currentExp;
        using (var get = new SqlCommand("SELECT MemberStatus, ExpiredAt FROM dbo.Members WITH (UPDLOCK, HOLDLOCK) WHERE MemberId = @id", c, tx))
        {
            get.Parameters.AddWithValue("@id", memberId);
            using var r = get.ExecuteReader();
            if (!r.Read()) throw new Exception("Không tìm thấy hồ sơ độc giả.");
            status = r.GetString(0);
            currentExp = r.IsDBNull(1) ? null : r.GetDateTime(1);
        }

        if (status == "Closed")
            throw new Exception("Thẻ đã đóng vĩnh viễn (Closed) — không thể gia hạn.");

        DateTime baseDate = currentExp.HasValue && currentExp.Value.Date > DateTime.Today
            ? currentExp.Value.Date
            : DateTime.Today;
        DateTime newExp = baseDate.AddYears(addYears);
        string newStatus = status == "Expired" ? "Active" : status;

        using (var upd = new SqlCommand("UPDATE dbo.Members SET ExpiredAt = @exp, MemberStatus = @st WHERE MemberId = @id", c, tx))
        {
            upd.Parameters.AddWithValue("@exp", newExp);
            upd.Parameters.AddWithValue("@st", newStatus);
            upd.Parameters.AddWithValue("@id", memberId);
            upd.ExecuteNonQuery();
        }
        tx.Commit();
        return newExp;
    }

    public (DataTable Loans, DataTable Fines) GetMemberActivityHistory(int memberId)
    {
        RequireStaff();
        EnsureFinesAndRenewalSchema();
        var loans = Query("""
            SELECT
                l.LoanCode AS [Mã phiếu],
                b.Title AS [Tên sách],
                c.Barcode AS [Mã vạch],
                l.BorrowedAt AS [Ngày mượn],
                i.DueAt AS [Hạn trả],
                i.ReturnedAt AS [Ngày trả],
                i.ItemStatus,
                i.ReturnCondition
            FROM dbo.LoanItems i
            JOIN dbo.Loans l ON l.LoanId = i.LoanId
            JOIN dbo.BookCopies c ON c.BookCopyId = i.BookCopyId
            JOIN dbo.Books b ON b.BookId = c.BookId
            WHERE l.MemberId = @m
            ORDER BY l.BorrowedAt DESC, i.LoanItemId DESC;
            """, new SqlParameter("@m", memberId));

        var fines = Query("""
            SELECT
                f.FineCode AS [Mã phạt],
                f.FineType,
                f.Amount AS [Số tiền (VNĐ)],
                f.FineStatus,
                f.CreatedAt AS [Ngày lập],
                f.PaidAt AS [Ngày xử lý],
                COALESCE(f.Reason, N'') AS [Lý do]
            FROM dbo.Fines f
            WHERE f.MemberId = @m
            ORDER BY f.CreatedAt DESC, f.FineId DESC;
            """, new SqlParameter("@m", memberId));

        return (loans, fines);
    }

    public void BackupDatabase(string targetBakPath)
    {
        RequireStaff();
        if (string.IsNullOrWhiteSpace(targetBakPath))
            throw new ArgumentException("Vui lòng chọn đường dẫn lưu file sao lưu (.bak).");

        var csb = new SqlConnectionStringBuilder(ConnectionString);
        string dbName = csb.InitialCatalog;
        if (string.IsNullOrWhiteSpace(dbName))
            throw new InvalidOperationException("Không xác định được tên cơ sở dữ liệu hiện tại.");

        string? dir = Path.GetDirectoryName(targetBakPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var masterCsb = new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = "master" };
        using var c = new SqlConnection(masterCsb.ConnectionString);
        c.Open();
        using var cmd = new SqlCommand($"BACKUP DATABASE {Quote(dbName)} TO DISK = @path WITH FORMAT, INIT, NAME = @name;", c);
        cmd.CommandTimeout = 180;
        cmd.Parameters.AddWithValue("@path", targetBakPath);
        cmd.Parameters.AddWithValue("@name", $"SLib Backup {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        cmd.ExecuteNonQuery();
    }
}
