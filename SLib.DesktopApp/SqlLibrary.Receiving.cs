using System.Data;
using Microsoft.Data.SqlClient;

namespace SLib.DesktopApp;

internal sealed record ReceivingLine(int? BookId, string NewTitle, int Quantity);

internal sealed record ReceivingWaitlistNotice(int BookId, string Title, int WaitingCount);

public sealed partial class SqlLibrary
{
    public DataTable ListActiveBooksForReceiving()
    {
        RequireStaff();
        return Query("""
            SELECT
                b.BookId,
                b.Title,
                COALESCE(b.ISBN, '') AS ISBN,
                (SELECT COUNT(*) FROM dbo.BookCopies c WHERE c.BookId = b.BookId) AS TotalCopies,
                CONCAT(
                    b.Title,
                    N'  ·  Mã ', b.BookId,
                    CASE WHEN NULLIF(LTRIM(RTRIM(b.ISBN)), '') IS NOT NULL THEN N'  ·  ' + b.ISBN ELSE N'' END,
                    N'  (đang có ', (SELECT COUNT(*) FROM dbo.BookCopies c WHERE c.BookId = b.BookId), N' cuốn)'
                ) AS DisplayText
            FROM dbo.Books b
            WHERE b.IsActive = 1
            ORDER BY b.Title ASC, b.BookId ASC;
            """);
    }

    public DataTable ListActiveLocations()
    {
        RequireStaff();
        return Query("""
            SELECT
                LocationId,
                LocationCode,
                LocationName,
                CONCAT_WS(N' · ',
                    CASE WHEN NULLIF(LTRIM(RTRIM(Floor)), N'') IS NOT NULL THEN N'Tầng ' + Floor END,
                    CASE WHEN NULLIF(LTRIM(RTRIM(Room)), N'') IS NOT NULL THEN N'Phòng ' + Room END,
                    CASE WHEN NULLIF(LTRIM(RTRIM(Shelf)), N'') IS NOT NULL THEN N'Kệ ' + Shelf END,
                    LocationName
                ) + N' (' + LocationCode + N')' AS DisplayText
            FROM dbo.Locations
            WHERE IsActive = 1
            ORDER BY Floor, Room, Shelf, LocationName;
            """);
    }

    public int CreateQuickLocation(string code, string name, string? floor, string? room, string? shelf)
    {
        RequireStaff();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Vui lòng nhập Mã vị trí và Tên vị trí.");

        using var connection = Connect();
        using var command = new SqlCommand("""
            INSERT dbo.Locations (LocationCode, LocationName, Floor, Room, Shelf, IsActive)
            OUTPUT INSERTED.LocationId
            VALUES (@code, @name, @floor, @room, @shelf, 1);
            """, connection);
        command.Parameters.AddWithValue("@code", code.Trim());
        command.Parameters.AddWithValue("@name", name.Trim());
        command.Parameters.AddWithValue("@floor", string.IsNullOrWhiteSpace(floor) ? DBNull.Value : floor.Trim());
        command.Parameters.AddWithValue("@room", string.IsNullOrWhiteSpace(room) ? DBNull.Value : room.Trim());
        command.Parameters.AddWithValue("@shelf", string.IsNullOrWhiteSpace(shelf) ? DBNull.Value : shelf.Trim());
        return Convert.ToInt32(command.ExecuteScalar()!);
    }

    internal List<ReceivingWaitlistNotice> ReceiveBooks(
        IReadOnlyList<ReceivingLine> lines,
        DateTime receivedOn,
        int? locationId = null,
        decimal? acquisitionPrice = null)
    {
        RequireStaff();
        if (lines.Count == 0 || lines.Any(line => line.Quantity <= 0)
            || lines.Sum(line => (long)line.Quantity) > 10000)
            throw new ArgumentException("Mỗi đợt nhận từ 1 đến 10.000 bản sách.");
        if (acquisitionPrice is < 0)
            throw new ArgumentException("Giá nhập phải lớn hơn hoặc bằng 0.");

        using var connection = Connect();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        if (locationId.HasValue)
        {
            using var checkLoc = new SqlCommand("SELECT LocationId FROM dbo.Locations WHERE LocationId = @loc AND IsActive = 1", connection, transaction);
            checkLoc.Parameters.AddWithValue("@loc", locationId.Value);
            if (checkLoc.ExecuteScalar() == null)
                throw new InvalidOperationException("Vị trí lưu trữ đã chọn không tồn tại hoặc đã ngừng hoạt động.");
        }

        using var createTitle = new SqlCommand("""
            IF EXISTS (SELECT 1 FROM dbo.Books WITH (UPDLOCK,HOLDLOCK) WHERE Title = @title)
                THROW 50002, N'Tựa này đã có trong danh mục. Hãy chọn đầu sách có sẵn hoặc gộp các dòng trùng.', 1;
            INSERT dbo.Books (Title) VALUES (@title);
            SELECT CONVERT(int, SCOPE_IDENTITY());
            """, connection, transaction);
        var titleParameter = createTitle.Parameters.Add("@title", SqlDbType.NVarChar, 300);

        using var command = new SqlCommand("""
            IF NOT EXISTS (SELECT 1 FROM dbo.Books WHERE BookId = @book AND IsActive = 1)
                THROW 50001, N'Đầu sách không tồn tại hoặc đã ngừng hoạt động.', 1;
            INSERT dbo.BookCopies (BookId, Barcode, LocationId, AcquisitionDate, AcquisitionPrice)
            SELECT TOP (@quantity) @book,
                'SL-' + RIGHT('000' + CAST(@book AS VARCHAR(10)), 3) + '-' + UPPER(LEFT(REPLACE(CONVERT(varchar(36), NEWID()), '-', ''), 6)),
                @location, @date, @price
            FROM (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9)) AS a(n)
            CROSS JOIN (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9)) AS b(n)
            CROSS JOIN (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9)) AS c(n)
            CROSS JOIN (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9)) AS d(n);
            """, connection, transaction);
        var book = command.Parameters.Add("@book", SqlDbType.Int);
        var count = command.Parameters.Add("@quantity", SqlDbType.Int);
        command.Parameters.Add("@location", SqlDbType.Int).Value = (object?)locationId ?? DBNull.Value;
        command.Parameters.Add("@date", SqlDbType.Date).Value = receivedOn.Date;
        var priceParam = command.Parameters.Add("@price", SqlDbType.Decimal);
        priceParam.Precision = 18;
        priceParam.Scale = 2;
        priceParam.Value = (object?)acquisitionPrice ?? DBNull.Value;

        var affectedBookIds = new HashSet<int>();
        for (int index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            try
            {
                int resolvedBookId;
                if (line.BookId is int id) resolvedBookId = id;
                else
                {
                    titleParameter.Value = line.NewTitle;
                    resolvedBookId = (int)createTitle.ExecuteScalar()!;
                }
                book.Value = resolvedBookId;
                count.Value = line.Quantity;
                command.ExecuteNonQuery();
                affectedBookIds.Add(resolvedBookId);
            }
            catch (SqlException error)
            {
                throw new InvalidOperationException($"Dòng nhập {index + 1}: {error.Message}", error);
            }
        }

        var notices = new List<ReceivingWaitlistNotice>();
        using (var hasHoldsCmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.LoanHolds', 'U') IS NOT NULL THEN 1 ELSE 0 END", connection, transaction))
        {
            if (Convert.ToInt32(hasHoldsCmd.ExecuteScalar()) == 1 && affectedBookIds.Count > 0)
            {
                using var wlCmd = new SqlCommand("""
                    SELECT b.BookId, b.Title, COUNT(*) AS WaitingCount
                    FROM dbo.LoanHolds h
                    JOIN dbo.Books b ON b.BookId = h.BookId
                    WHERE h.BookId = @b
                      AND h.HoldType = 'Waitlist'
                      AND h.HoldStatus = 'Waiting'
                    GROUP BY b.BookId, b.Title;
                    """, connection, transaction);
                var bParam = wlCmd.Parameters.Add("@b", SqlDbType.Int);
                foreach (int bid in affectedBookIds)
                {
                    bParam.Value = bid;
                    using var r = wlCmd.ExecuteReader();
                    if (r.Read())
                        notices.Add(new ReceivingWaitlistNotice(r.GetInt32(0), r.GetString(1), r.GetInt32(2)));
                }
            }
        }

        transaction.Commit();
        return notices;
    }
}
