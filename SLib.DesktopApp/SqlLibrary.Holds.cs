using System.Data;
using Microsoft.Data.SqlClient;

namespace SLib.DesktopApp;

public sealed partial class SqlLibrary
{
    public void EnsureLoanHoldsTable()
    {
        RequireStaff();
        Query("""
            IF OBJECT_ID('dbo.LoanHolds', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LoanHolds
                (
                    HoldId          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoanHolds PRIMARY KEY,
                    HoldCode        VARCHAR(30) NOT NULL CONSTRAINT UQ_LoanHolds_Code UNIQUE,
                    MemberId        INT NOT NULL CONSTRAINT FK_LoanHolds_Members REFERENCES dbo.Members(MemberId),
                    BookId          INT NOT NULL CONSTRAINT FK_LoanHolds_Books REFERENCES dbo.Books(BookId),
                    BookCopyId      INT NULL CONSTRAINT FK_LoanHolds_BookCopies REFERENCES dbo.BookCopies(BookCopyId),
                    HoldType        VARCHAR(20) NOT NULL CONSTRAINT CK_LoanHolds_Type CHECK (HoldType IN ('Pickup', 'Waitlist')),
                    HoldStatus      VARCHAR(20) NOT NULL CONSTRAINT DF_LoanHolds_Status DEFAULT ('Waiting')
                                        CONSTRAINT CK_LoanHolds_Status CHECK (HoldStatus IN ('Waiting', 'Approved', 'Cancelled', 'Expired')),
                    CreatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_LoanHolds_CreatedAt DEFAULT (SYSDATETIME()),
                    ExpiresAt       DATETIME2(0) NOT NULL,
                    Notes           NVARCHAR(500) NULL
                );
                CREATE INDEX IX_LoanHolds_Active ON dbo.LoanHolds(HoldStatus, HoldType, ExpiresAt);
                CREATE INDEX IX_LoanHolds_Member ON dbo.LoanHolds(MemberId, HoldStatus);
                CREATE INDEX IX_LoanHolds_Book ON dbo.LoanHolds(BookId, HoldStatus, HoldType);
            END
            """);
    }

    public int ReleaseExpiredHolds()
    {
        RequireStaff();
        EnsureLoanHoldsTable();
        using var c = Connect();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        using var cmd = new SqlCommand("""
            DECLARE @expired TABLE (HoldId INT, BookCopyId INT NULL);

            UPDATE dbo.LoanHolds
            SET HoldStatus = 'Expired'
            OUTPUT INSERTED.HoldId, INSERTED.BookCopyId INTO @expired
            WHERE HoldStatus = 'Waiting' AND ExpiresAt < SYSDATETIME();

            UPDATE c
            SET CopyStatus = 'Available'
            FROM dbo.BookCopies c
            JOIN @expired e ON e.BookCopyId = c.BookCopyId
            WHERE c.CopyStatus = 'Reserved'
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.LoanHolds h
                  WHERE h.BookCopyId = c.BookCopyId AND h.HoldStatus = 'Waiting'
              );

            SELECT COUNT(*) FROM @expired;
            """, c, tx);
        int released = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
        tx.Commit();
        return released;
    }

    public string CreateTitlePickupHolds(int memberId, IReadOnlyList<int> bookIds, int holdMinutes, string? notes)
    {
        RequireStaff();
        EnsureLoanHoldsTable();
        ReleaseExpiredHolds();

        if (bookIds == null || bookIds.Count == 0)
            throw new ArgumentException("Chọn ít nhất một đầu sách để đưa vào hàng chờ đi lấy sách.");
        if (holdMinutes is < 5 or > 2880)
            throw new ArgumentException("Thời gian tạm giữ phải từ 5 phút đến 48 giờ.");

        using var c = Connect();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        object? Scalar(string sql, params SqlParameter[] p)
        {
            using var cmd = new SqlCommand(sql, c, tx);
            cmd.Parameters.AddRange(p);
            return cmd.ExecuteScalar();
        }

        ValidateMemberForHoldOrBorrow(Scalar, memberId, bookIds.Count);

        foreach (var grp in bookIds.GroupBy(id => id))
        {
            int bookId = grp.Key;
            int need = grp.Count();

            var titleObj = Scalar("SELECT Title FROM dbo.Books WITH (UPDLOCK, HOLDLOCK) WHERE BookId = @b AND IsActive = 1",
                new SqlParameter("@b", bookId));
            if (titleObj == null)
                throw new Exception($"Đầu sách #{bookId} không tồn tại hoặc đã ngừng lưu hành.");

            string title = titleObj.ToString()!;
            int availCopies = Convert.ToInt32(Scalar("""
                SELECT COUNT(*)
                FROM dbo.BookCopies WITH (UPDLOCK, HOLDLOCK)
                WHERE BookId = @b AND CopyStatus = 'Available' AND CopyCondition <> 'Damaged'
                """, new SqlParameter("@b", bookId)));
            int pendingTitleHolds = Convert.ToInt32(Scalar("""
                SELECT COUNT(*)
                FROM dbo.LoanHolds WITH (UPDLOCK, HOLDLOCK)
                WHERE BookId = @b AND HoldStatus = 'Waiting' AND HoldType = 'Pickup' AND BookCopyId IS NULL
                """, new SqlParameter("@b", bookId)));

            int freeSlots = availCopies - pendingTitleHolds;
            if (freeSlots < need)
                throw new Exception($"Đầu sách “{title}” chỉ còn {Math.Max(0, freeSlots)} suất trống trên kệ (đã có {pendingTitleHolds} suất đang chờ lấy). Hãy làm mới hoặc dùng Đặt trước.");
        }

        DateTime expiresAt = DateTime.Now.AddMinutes(holdMinutes);
        string firstCode = "";
        foreach (int bookId in bookIds)
        {
            string code = "HC" + DateTime.Now.ToString("yyMMddHHmmss") + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
            if (firstCode == "") firstCode = code;

            Scalar("""
                INSERT dbo.LoanHolds (HoldCode, MemberId, BookId, BookCopyId, HoldType, ExpiresAt, Notes)
                VALUES (@code, @member, @book, NULL, 'Pickup', @expires, @notes);
                """,
                new SqlParameter("@code", code),
                new SqlParameter("@member", memberId),
                new SqlParameter("@book", bookId),
                new SqlParameter("@expires", expiresAt),
                new SqlParameter("@notes", string.IsNullOrWhiteSpace(notes) ? DBNull.Value : notes.Trim()));
        }

        tx.Commit();
        return firstCode;
    }

    public string CreateWaitlistHold(int memberId, int bookId, string? notes)
    {
        RequireStaff();
        EnsureLoanHoldsTable();
        ReleaseExpiredHolds();

        using var c = Connect();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        object? Scalar(string sql, params SqlParameter[] p)
        {
            using var cmd = new SqlCommand(sql, c, tx);
            cmd.Parameters.AddRange(p);
            return cmd.ExecuteScalar();
        }

        ValidateMemberForHoldOrBorrow(Scalar, memberId, 1);

        var bookActive = Scalar("SELECT BookId FROM dbo.Books WHERE BookId = @book AND IsActive = 1", new SqlParameter("@book", bookId));
        if (bookActive == null) throw new Exception("Đầu sách không tồn tại hoặc đã ngừng lưu hành.");

        int avail = Convert.ToInt32(Scalar("SELECT COUNT(*) FROM dbo.BookCopies WHERE BookId = @book AND CopyStatus = 'Available' AND CopyCondition <> 'Damaged'", new SqlParameter("@book", bookId)));
        int pendingTitleHolds = Convert.ToInt32(Scalar("SELECT COUNT(*) FROM dbo.LoanHolds WHERE BookId = @book AND HoldStatus = 'Waiting' AND HoldType = 'Pickup' AND BookCopyId IS NULL", new SqlParameter("@book", bookId)));
        int freeSlots = Math.Max(0, avail - pendingTitleHolds);
        if (freeSlots > 0)
            throw new Exception($"Đầu sách này hiện vẫn còn {freeSlots} suất sẵn sàng trên kệ — hãy dùng chức năng Giữ suất đi lấy hoặc Lập phiếu mượn trực tiếp.");

        int dup = Convert.ToInt32(Scalar("SELECT COUNT(*) FROM dbo.LoanHolds WHERE MemberId = @m AND BookId = @b AND HoldStatus = 'Waiting'",
            new SqlParameter("@m", memberId), new SqlParameter("@b", bookId)));
        if (dup > 0) throw new Exception("Độc giả này đã có trong hàng chờ của đầu sách này.");

        string code = "DT" + DateTime.Now.ToString("yyMMddHHmmss") + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        Scalar("""
            INSERT dbo.LoanHolds (HoldCode, MemberId, BookId, BookCopyId, HoldType, ExpiresAt, Notes)
            VALUES (@code, @member, @book, NULL, 'Waitlist', DATEADD(DAY, 7, SYSDATETIME()), @notes);
            """,
            new SqlParameter("@code", code),
            new SqlParameter("@member", memberId),
            new SqlParameter("@book", bookId),
            new SqlParameter("@notes", string.IsNullOrWhiteSpace(notes) ? "Đặt trước khi kho tạm hết" : notes.Trim()));

        tx.Commit();
        return code;
    }

    static void ValidateMemberForHoldOrBorrow(Func<string, SqlParameter[], object?> scalar, int memberId, int requestedCount, int alreadyCountedHolds = 0)
    {
        var memberType = scalar("""
            SELECT MemberTypeId
            FROM dbo.Members WITH (UPDLOCK, HOLDLOCK)
            WHERE MemberId = @id
              AND MemberStatus = 'Active'
              AND (ExpiredAt IS NULL OR ExpiredAt >= CONVERT(date, GETDATE()))
            """, [new SqlParameter("@id", memberId)]);
        if (memberType == null)
            throw new Exception("Thẻ độc giả không hoạt động hoặc đã hết hạn.");

        int typeActive = Convert.ToInt32(scalar("SELECT CASE WHEN IsActive = 1 THEN 1 ELSE 0 END FROM dbo.MemberTypes WHERE MemberTypeId = @id",
            [new SqlParameter("@id", memberType)]) ?? 0);
        if (typeActive != 1)
            throw new Exception("Loại độc giả của thẻ này đã ngừng hoạt động.");

        int overdue = Convert.ToInt32(scalar("""
            SELECT COUNT(*)
            FROM dbo.LoanItems i
            JOIN dbo.Loans l ON l.LoanId = i.LoanId
            WHERE l.MemberId = @id AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL AND i.DueAt < SYSDATETIME()
            """, [new SqlParameter("@id", memberId)]));
        if (overdue > 0)
            throw new Exception($"Độc giả đang có {overdue} cuốn quá hạn chưa trả. Vui lòng thu hồi sách quá hạn trước.");

        decimal unpaidFines = Convert.ToDecimal(scalar("""
            IF OBJECT_ID('dbo.Fines', 'U') IS NOT NULL
                SELECT COALESCE(SUM(Amount), 0) FROM dbo.Fines WHERE MemberId = @id AND FineStatus = 'Unpaid'
            ELSE SELECT 0;
            """, [new SqlParameter("@id", memberId)]) ?? 0m);
        if (unpaidFines > 0)
            throw new Exception($"Độc giả đang còn nợ tiền phạt {unpaidFines:N0} VNĐ chưa thanh toán. Vui lòng thu phạt tại mục Phạt & Đền bù trước khi mượn mới.");

        int max = Convert.ToInt32(scalar("SELECT MaxActiveLoans FROM dbo.MemberTypes WHERE MemberTypeId = @id", [new SqlParameter("@id", memberType)]) ?? 0);
        int activeLoans = Convert.ToInt32(scalar("""
            SELECT COUNT(*)
            FROM dbo.LoanItems i
            JOIN dbo.Loans l ON l.LoanId = i.LoanId
            WHERE l.MemberId = @id AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL
            """, [new SqlParameter("@id", memberId)]));
        int activeHolds = Convert.ToInt32(scalar("""
            SELECT COUNT(*)
            FROM dbo.LoanHolds
            WHERE MemberId = @id AND HoldStatus = 'Waiting'
            """, [new SqlParameter("@id", memberId)]));

        int effectiveHolds = Math.Max(0, activeHolds - alreadyCountedHolds);
        if (activeLoans + effectiveHolds + requestedCount > max)
            throw new Exception($"Vượt hạn mức (đang mượn {activeLoans}, đang chờ {effectiveHolds} / tối đa {max} cuốn).");
    }

    public DataTable ListAvailableCopiesForBook(int bookId, bool includeOtherDeskReserved = false)
    {
        RequireStaff();
        string statusFilter = includeOtherDeskReserved
            ? "c.CopyStatus IN ('Available', 'Reserved')"
            : "c.CopyStatus = 'Available'";
        return Query($"""
            SELECT
                c.BookCopyId,
                c.Barcode,
                c.CopyStatus,
                c.CopyCondition,
                CASE
                    WHEN l.LocationId IS NULL THEN N'Chưa gán vị trí kệ'
                    ELSE CONCAT_WS(N' · ',
                        CASE WHEN NULLIF(LTRIM(RTRIM(l.Floor)), N'') IS NOT NULL THEN N'Tầng ' + l.Floor END,
                        CASE WHEN NULLIF(LTRIM(RTRIM(l.Room)), N'') IS NOT NULL THEN N'Phòng ' + l.Room END,
                        CASE WHEN NULLIF(LTRIM(RTRIM(l.Shelf)), N'') IS NOT NULL THEN N'Kệ ' + l.Shelf END
                    )
                END AS LocationDisplay
            FROM dbo.BookCopies c
            LEFT JOIN dbo.Locations l ON l.LocationId = c.LocationId
            WHERE c.BookId = @bookId
              AND {statusFilter}
              AND c.CopyCondition <> 'Damaged'
            ORDER BY CASE c.CopyStatus WHEN 'Available' THEN 0 ELSE 1 END, c.Barcode;
            """, new SqlParameter("@bookId", bookId));
    }

    public DataTable ListActiveHolds(bool includeHistory = false)
    {
        RequireStaff();
        EnsureLoanHoldsTable();
        ReleaseExpiredHolds();

        string where = includeHistory ? "" : "WHERE h.HoldStatus = 'Waiting'";
        return Query($"""
            SELECT
                h.HoldId,
                h.HoldCode AS [Mã chờ],
                h.MemberId,
                m.MemberCode AS [Mã thẻ],
                m.FullName AS [Độc giả],
                COALESCE(m.Phone, '') AS [Điện thoại],
                h.BookId,
                b.Title AS [Tên sách],
                h.BookCopyId,
                COALESCE(c.Barcode, '') AS AssignedBarcode,
                CASE
                    WHEN h.BookCopyId IS NOT NULL THEN c.Barcode
                    WHEN h.HoldType = 'Pickup' THEN N'Bản bất kỳ cùng tựa'
                    ELSE N'(Chờ sách trả về)'
                END AS [Mã vạch giữ],
                CASE
                    WHEN h.HoldType = 'Waitlist' AND h.BookCopyId IS NULL THEN N'Đặt trước khi hết sách'
                    WHEN h.BookCopyId IS NOT NULL AND loc.LocationId IS NOT NULL THEN CONCAT_WS(N' · ',
                        CASE WHEN NULLIF(LTRIM(RTRIM(loc.Floor)), N'') IS NOT NULL THEN N'Tầng ' + loc.Floor END,
                        CASE WHEN NULLIF(LTRIM(RTRIM(loc.Room)), N'') IS NOT NULL THEN N'Phòng ' + loc.Room END,
                        CASE WHEN NULLIF(LTRIM(RTRIM(loc.Shelf)), N'') IS NOT NULL THEN N'Kệ ' + loc.Shelf END
                    )
                    WHEN h.BookCopyId IS NULL THEN COALESCE((
                        SELECT STRING_AGG(sl.LocText, N' | ')
                        FROM (
                            SELECT DISTINCT
                                CASE
                                    WHEN l2.LocationId IS NULL THEN N'Chưa gán vị trí kệ'
                                    ELSE CONCAT_WS(N' · ',
                                        CASE WHEN NULLIF(LTRIM(RTRIM(l2.Floor)), N'') IS NOT NULL THEN N'Tầng ' + l2.Floor END,
                                        CASE WHEN NULLIF(LTRIM(RTRIM(l2.Room)), N'') IS NOT NULL THEN N'Phòng ' + l2.Room END,
                                        CASE WHEN NULLIF(LTRIM(RTRIM(l2.Shelf)), N'') IS NOT NULL THEN N'Kệ ' + l2.Shelf END
                                    )
                                END AS LocText
                            FROM dbo.BookCopies c2
                            LEFT JOIN dbo.Locations l2 ON l2.LocationId = c2.LocationId
                            WHERE c2.BookId = h.BookId AND c2.CopyStatus = 'Available' AND c2.CopyCondition <> 'Damaged'
                        ) sl
                    ), N'Chưa gán vị trí kệ')
                    ELSE N'Giữ sẵn tại quầy'
                END AS [Vị trí kệ],
                h.HoldType,
                CASE
                    WHEN h.HoldType = 'Pickup' AND h.BookCopyId IS NOT NULL THEN N'Giữ tại quầy'
                    WHEN h.HoldType = 'Pickup' THEN N'Chờ lấy trên kệ'
                    ELSE N'Đặt trước'
                END AS [Loại chờ],
                h.CreatedAt AS [Tạo lúc],
                h.ExpiresAt AS [Hết hạn giữ],
                h.HoldStatus,
                mt.LoanPeriodDays,
                (SELECT COUNT(*) FROM dbo.BookCopies c3 WHERE c3.BookId = h.BookId AND c3.CopyStatus = 'Available' AND c3.CopyCondition <> 'Damaged') AS BookAvailableCount,
                COALESCE(h.Notes, N'') AS [Ghi chú]
            FROM dbo.LoanHolds h
            JOIN dbo.Members m ON m.MemberId = h.MemberId
            JOIN dbo.MemberTypes mt ON mt.MemberTypeId = m.MemberTypeId
            JOIN dbo.Books b ON b.BookId = h.BookId
            LEFT JOIN dbo.BookCopies c ON c.BookCopyId = h.BookCopyId
            LEFT JOIN dbo.Locations loc ON loc.LocationId = c.LocationId
            {where}
            ORDER BY
                CASE h.HoldStatus WHEN 'Waiting' THEN 0 ELSE 1 END,
                CASE h.HoldType WHEN 'Pickup' THEN 0 ELSE 1 END,
                h.CreatedAt ASC;
            """);
    }

    public int CountWaitingHolds()
    {
        RequireStaff();
        EnsureLoanHoldsTable();
        ReleaseExpiredHolds();
        var t = Query("SELECT COUNT(*) FROM dbo.LoanHolds WHERE HoldStatus = 'Waiting'");
        return Convert.ToInt32(t.Rows[0][0]);
    }

    public string ApprovePickupHolds(IReadOnlyList<(int HoldId, string? ActualBarcode)> items, DateTime due, string? notes = null)
    {
        RequireStaff();
        EnsureLoanHoldsTable();
        ReleaseExpiredHolds();

        if (items == null || items.Count == 0)
            throw new ArgumentException("Chọn ít nhất một dòng hàng chờ để duyệt.");
        if (items.Select(x => x.HoldId).Distinct().Count() != items.Count)
            throw new ArgumentException("Danh sách duyệt có dòng hàng chờ bị trùng.");

        using var c = Connect();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        object? Scalar(string sql, params SqlParameter[] p)
        {
            using var cmd = new SqlCommand(sql, c, tx);
            cmd.Parameters.AddRange(p);
            return cmd.ExecuteScalar();
        }

        var holdRows = new List<(int HoldId, int MemberId, int BookId, string BookTitle, int? ReservedCopyId, string HoldType, string? ActualBarcode)>();
        foreach (var item in items)
        {
            using var cmd = new SqlCommand("""
                SELECT h.HoldId, h.MemberId, h.BookId, b.Title, h.BookCopyId, h.HoldType, h.HoldStatus
                FROM dbo.LoanHolds h WITH (UPDLOCK, HOLDLOCK)
                JOIN dbo.Books b ON b.BookId = h.BookId
                WHERE h.HoldId = @id
                """, c, tx);
            cmd.Parameters.AddWithValue("@id", item.HoldId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) throw new Exception($"Không tìm thấy lượt chờ #{item.HoldId}.");
            if (r.GetString(6) != "Waiting") throw new Exception("Lượt chờ này đã được xử lý hoặc đã hết hạn giữ.");
            string holdType = r.GetString(5);
            int? reservedCopyId = r.IsDBNull(4) ? null : r.GetInt32(4);
            holdRows.Add((r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetString(3), reservedCopyId, holdType, item.ActualBarcode?.Trim()));
        }

        int memberId = holdRows[0].MemberId;
        if (holdRows.Any(x => x.MemberId != memberId))
            throw new Exception("Chỉ được duyệt gom các dòng chờ của cùng một độc giả vào một phiếu mượn.");

        var memberType = Scalar("""
            SELECT MemberTypeId FROM dbo.Members WITH (UPDLOCK, HOLDLOCK)
            WHERE MemberId = @id AND MemberStatus = 'Active' AND (ExpiredAt IS NULL OR ExpiredAt >= CONVERT(date, GETDATE()))
            """, new SqlParameter("@id", memberId));
        if (memberType == null) throw new Exception("Thẻ độc giả không hoạt động hoặc đã hết hạn.");

        int overdue = Convert.ToInt32(Scalar("""
            SELECT COUNT(*) FROM dbo.LoanItems i JOIN dbo.Loans l ON l.LoanId = i.LoanId
            WHERE l.MemberId = @id AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL AND i.DueAt < SYSDATETIME()
            """, new SqlParameter("@id", memberId)));
        if (overdue > 0) throw new Exception($"Độc giả đang có {overdue} cuốn quá hạn chưa trả.");

        decimal unpaidFines = Convert.ToDecimal(Scalar("""
            IF OBJECT_ID('dbo.Fines', 'U') IS NOT NULL
                SELECT COALESCE(SUM(Amount), 0) FROM dbo.Fines WHERE MemberId = @id AND FineStatus = 'Unpaid'
            ELSE SELECT 0;
            """, new SqlParameter("@id", memberId)) ?? 0m);
        if (unpaidFines > 0) throw new Exception($"Độc giả đang còn nợ tiền phạt {unpaidFines:N0} VNĐ chưa thanh toán.");

        int max = Convert.ToInt32(Scalar("SELECT MaxActiveLoans FROM dbo.MemberTypes WHERE MemberTypeId = @id AND IsActive = 1", new SqlParameter("@id", memberType)) ?? 0);
        int days = Convert.ToInt32(Scalar("SELECT LoanPeriodDays FROM dbo.MemberTypes WHERE MemberTypeId = @id", new SqlParameter("@id", memberType)));
        int activeLoans = Convert.ToInt32(Scalar("""
            SELECT COUNT(*) FROM dbo.LoanItems i JOIN dbo.Loans l ON l.LoanId = i.LoanId
            WHERE l.MemberId = @id AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL
            """, new SqlParameter("@id", memberId)));

        if (activeLoans + holdRows.Count > max)
            throw new Exception($"Vượt hạn mức mượn tối đa ({max} cuốn).");
        if (due.Date < DateTime.Today || (due.Date - DateTime.Today).Days > days)
            throw new Exception($"Hạn trả phải từ hôm nay đến tối đa {days} ngày theo loại độc giả.");

        var finalCopies = new List<(int HoldId, int CopyId)>();
        var usedCopyIds = new HashSet<int>();

        foreach (var h in holdRows)
        {
            int actualCopyId;
            if (!string.IsNullOrWhiteSpace(h.ActualBarcode))
            {
                using var findCmd = new SqlCommand("""
                    SELECT c.BookCopyId, c.BookId, b.Title, c.CopyStatus, c.CopyCondition
                    FROM dbo.BookCopies c WITH (UPDLOCK, HOLDLOCK)
                    JOIN dbo.Books b ON b.BookId = c.BookId
                    WHERE c.Barcode = @bc
                    """, c, tx);
                findCmd.Parameters.AddWithValue("@bc", h.ActualBarcode);
                using var fr = findCmd.ExecuteReader();
                if (!fr.Read()) throw new Exception($"Không tìm thấy mã vạch “{h.ActualBarcode}”.");
                int scannedCopyId = fr.GetInt32(0);
                int scannedBookId = fr.GetInt32(1);
                string scannedTitle = fr.GetString(2);
                string scannedStatus = fr.GetString(3);
                string scannedCond = fr.GetString(4);
                fr.Close();

                if (scannedBookId != h.BookId)
                    throw new Exception($"Mã vạch {h.ActualBarcode} thuộc đầu sách “{scannedTitle}”, không khớp với đầu sách đang chờ “{h.BookTitle}”.");

                if (h.ReservedCopyId.HasValue && scannedCopyId == h.ReservedCopyId.Value)
                {
                    if (scannedStatus != "Reserved" || scannedCond == "Damaged")
                        throw new Exception($"Bản sách {h.ActualBarcode} không còn ở trạng thái sẵn sàng ({scannedStatus} / {scannedCond}).");
                    actualCopyId = scannedCopyId;
                }
                else if (scannedStatus == "Available" && scannedCond != "Damaged")
                {
                    if (h.ReservedCopyId.HasValue)
                    {
                        Scalar("UPDATE dbo.BookCopies SET CopyStatus = 'Available' WHERE BookCopyId = @old AND CopyStatus = 'Reserved'",
                            new SqlParameter("@old", h.ReservedCopyId.Value));
                    }
                    actualCopyId = scannedCopyId;
                }
                else if (scannedStatus == "Reserved" && scannedCond != "Damaged")
                {
                    var otherHoldObj = Scalar("""
                        SELECT TOP 1 HoldId
                        FROM dbo.LoanHolds WITH (UPDLOCK, HOLDLOCK)
                        WHERE BookCopyId = @sc AND BookId = @b AND HoldStatus = 'Waiting' AND HoldId <> @cur
                        """,
                        new SqlParameter("@sc", scannedCopyId),
                        new SqlParameter("@b", h.BookId),
                        new SqlParameter("@cur", h.HoldId));

                    if (otherHoldObj != null && h.ReservedCopyId.HasValue)
                    {
                        Scalar("UPDATE dbo.LoanHolds SET BookCopyId = @swapCopy WHERE HoldId = @otherHold",
                            new SqlParameter("@swapCopy", h.ReservedCopyId.Value),
                            new SqlParameter("@otherHold", Convert.ToInt32(otherHoldObj)));
                        actualCopyId = scannedCopyId;
                    }
                    else if (otherHoldObj != null)
                    {
                        var replacementObj = Scalar("""
                            SELECT TOP 1 BookCopyId
                            FROM dbo.BookCopies WITH (UPDLOCK, HOLDLOCK)
                            WHERE BookId = @b AND CopyStatus = 'Available' AND CopyCondition <> 'Damaged' AND BookCopyId <> @sc
                            ORDER BY BookCopyId ASC
                            """,
                            new SqlParameter("@b", h.BookId),
                            new SqlParameter("@sc", scannedCopyId));
                        if (replacementObj == null)
                            throw new Exception($"Bản sách {h.ActualBarcode} đang được giữ riêng cho lượt đặt trước khác và kho không còn bản trống để hoán đổi.");
                        int replacementCopyId = Convert.ToInt32(replacementObj);
                        Scalar("""
                            UPDATE dbo.BookCopies SET CopyStatus = 'Reserved' WHERE BookCopyId = @rep;
                            UPDATE dbo.LoanHolds SET BookCopyId = @rep WHERE HoldId = @otherHold;
                            """,
                            new SqlParameter("@rep", replacementCopyId),
                            new SqlParameter("@otherHold", Convert.ToInt32(otherHoldObj)));
                        actualCopyId = scannedCopyId;
                    }
                    else
                    {
                        throw new Exception($"Bản sách {h.ActualBarcode} không sẵn sàng để mượn ({scannedStatus} / {scannedCond}).");
                    }
                }
                else
                {
                    throw new Exception($"Bản sách {h.ActualBarcode} không sẵn sàng để mượn ({scannedStatus} / {scannedCond}).");
                }
            }
            else if (h.ReservedCopyId.HasValue)
            {
                var ok = Scalar("SELECT BookCopyId FROM dbo.BookCopies WITH (UPDLOCK, HOLDLOCK) WHERE BookCopyId = @id AND CopyStatus = 'Reserved' AND CopyCondition <> 'Damaged'",
                    new SqlParameter("@id", h.ReservedCopyId.Value));
                if (ok == null)
                    throw new Exception($"Bản sách giữ sẵn cho “{h.BookTitle}” không còn ở trạng thái Reserved.");
                actualCopyId = h.ReservedCopyId.Value;
            }
            else
            {
                throw new Exception($"Vui lòng quét hoặc chọn mã vạch cuốn sách thực tế khách vừa cầm về cho đầu sách “{h.BookTitle}”.");
            }

            if (!usedCopyIds.Add(actualCopyId))
                throw new Exception($"Mã vạch {h.ActualBarcode} đang bị chọn trùng cho 2 dòng trong cùng phiếu mượn.");

            finalCopies.Add((h.HoldId, actualCopyId));
        }

        string loanCode = "PM" + DateTime.Now.ToString("yyMMddHHmmss") + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        int loanId = Convert.ToInt32(Scalar(
            "INSERT dbo.Loans(LoanCode, MemberId, Notes) OUTPUT INSERTED.LoanId VALUES(@code, @member, @notes)",
            new SqlParameter("@code", loanCode),
            new SqlParameter("@member", memberId),
            new SqlParameter("@notes", string.IsNullOrWhiteSpace(notes) ? DBNull.Value : notes.Trim()))!);

        DateTime dueAt = due.Date.AddDays(1).AddTicks(-TimeSpan.TicksPerSecond);
        foreach (var (holdId, copyId) in finalCopies)
        {
            Scalar("""
                INSERT dbo.LoanItems(LoanId, BookCopyId, DueAt) VALUES(@loan, @copy, @due);
                UPDATE dbo.BookCopies SET CopyStatus = 'OnLoan' WHERE BookCopyId = @copy;
                UPDATE dbo.LoanHolds SET HoldStatus = 'Approved', BookCopyId = @copy WHERE HoldId = @hold;
                """,
                new SqlParameter("@loan", loanId),
                new SqlParameter("@copy", copyId),
                new SqlParameter("@due", dueAt),
                new SqlParameter("@hold", holdId));
        }

        tx.Commit();
        return loanCode;
    }

    public void CancelHold(int holdId)
    {
        RequireStaff();
        EnsureLoanHoldsTable();
        using var c = Connect();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        using var cmd = new SqlCommand("""
            DECLARE @copy INT;
            SELECT @copy = BookCopyId FROM dbo.LoanHolds WITH (UPDLOCK, HOLDLOCK) WHERE HoldId = @id AND HoldStatus = 'Waiting';
            IF @@ROWCOUNT = 0 THROW 50001, N'Lượt chờ này không còn ở trạng thái đang chờ.', 1;

            UPDATE dbo.LoanHolds SET HoldStatus = 'Cancelled' WHERE HoldId = @id;
            IF @copy IS NOT NULL
                UPDATE dbo.BookCopies SET CopyStatus = 'Available' WHERE BookCopyId = @copy AND CopyStatus = 'Reserved';
            """, c, tx);
        cmd.Parameters.AddWithValue("@id", holdId);
        cmd.ExecuteNonQuery();
        tx.Commit();
    }

    public (string? WaitlistAlert, string? FineCode) ReturnWithWaitlistCheck(
        int itemId, string condition, string? notes, decimal? fineAmount = null, string? fineReason = null)
    {
        RequireStaff();
        EnsureLoanHoldsTable();
        EnsureFinesAndRenewalSchema();
        ReleaseExpiredHolds();

        if (!new[] { "New", "Good", "Fair", "Damaged" }.Contains(condition))
            throw new Exception("Tình trạng sách không hợp lệ.");
        if (fineAmount is < 0)
            throw new Exception("Số tiền phạt không được âm.");

        using var c = Connect();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        string? waitlistAlert = null;
        string? fineCode = null;

        int copyId, loanId, bookId, memberId;
        using (var getCmd = new SqlCommand("""
            SELECT i.BookCopyId, i.LoanId, c.BookId, l.MemberId
            FROM dbo.LoanItems i WITH (UPDLOCK, HOLDLOCK)
            JOIN dbo.Loans l ON l.LoanId = i.LoanId
            JOIN dbo.BookCopies c ON c.BookCopyId = i.BookCopyId
            WHERE i.LoanItemId = @id AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL;
            """, c, tx))
        {
            getCmd.Parameters.AddWithValue("@id", itemId);
            using var r = getCmd.ExecuteReader();
            if (!r.Read()) throw new Exception("Bản sách này không còn ở trạng thái đang mượn.");
            copyId = r.GetInt32(0);
            loanId = r.GetInt32(1);
            bookId = r.GetInt32(2);
            memberId = r.GetInt32(3);
        }

        using (var updItem = new SqlCommand("""
            UPDATE dbo.LoanItems
            SET ItemStatus = 'Returned',
                ReturnedAt = SYSDATETIME(),
                ReturnCondition = @condition,
                Notes = COALESCE(NULLIF(@notes, N''), Notes)
            WHERE LoanItemId = @id;

            IF NOT EXISTS (SELECT 1 FROM dbo.LoanItems WHERE LoanId = @loan AND ReturnedAt IS NULL)
                UPDATE dbo.Loans SET LoanStatus = 'Completed' WHERE LoanId = @loan;
            """, c, tx))
        {
            updItem.Parameters.AddWithValue("@id", itemId);
            updItem.Parameters.AddWithValue("@loan", loanId);
            updItem.Parameters.AddWithValue("@condition", condition);
            updItem.Parameters.AddWithValue("@notes", (notes ?? "").Trim());
            updItem.ExecuteNonQuery();
        }

        if (condition == "Damaged")
        {
            using var dmgCmd = new SqlCommand("UPDATE dbo.BookCopies SET CopyStatus = 'Withdrawn', CopyCondition = 'Damaged' WHERE BookCopyId = @copy", c, tx);
            dmgCmd.Parameters.AddWithValue("@copy", copyId);
            dmgCmd.ExecuteNonQuery();
        }
        else
        {
            int? waitingHoldId = null;
            string waitingName = "", waitingPhone = "", waitingCode = "";
            using (var wlCmd = new SqlCommand("""
                SELECT TOP 1 h.HoldId, h.HoldCode, m.FullName, COALESCE(m.Phone, '')
                FROM dbo.LoanHolds h WITH (UPDLOCK, HOLDLOCK)
                JOIN dbo.Members m ON m.MemberId = h.MemberId
                WHERE h.BookId = @book
                  AND h.HoldType = 'Waitlist'
                  AND h.HoldStatus = 'Waiting'
                  AND m.MemberStatus = 'Active'
                  AND (m.ExpiredAt IS NULL OR m.ExpiredAt >= CONVERT(date, GETDATE()))
                ORDER BY h.CreatedAt ASC, h.HoldId ASC;
                """, c, tx))
            {
                wlCmd.Parameters.AddWithValue("@book", bookId);
                using var wr = wlCmd.ExecuteReader();
                if (wr.Read())
                {
                    waitingHoldId = wr.GetInt32(0);
                    waitingCode = wr.GetString(1);
                    waitingName = wr.GetString(2);
                    waitingPhone = wr.GetString(3);
                }
            }

            if (waitingHoldId.HasValue)
            {
                using var reserveCmd = new SqlCommand("""
                    UPDATE dbo.BookCopies SET CopyStatus = 'Reserved', CopyCondition = @cond WHERE BookCopyId = @copy;
                    UPDATE dbo.LoanHolds
                    SET HoldType = 'Pickup',
                        BookCopyId = @copy,
                        ExpiresAt = DATEADD(HOUR, 48, SYSDATETIME()),
                        Notes = N'Sách vừa được trả — giữ tại quầy 48 giờ chờ độc giả đến nhận'
                    WHERE HoldId = @hold;
                    """, c, tx);
                reserveCmd.Parameters.AddWithValue("@cond", condition);
                reserveCmd.Parameters.AddWithValue("@copy", copyId);
                reserveCmd.Parameters.AddWithValue("@hold", waitingHoldId.Value);
                reserveCmd.ExecuteNonQuery();

                waitlistAlert = $"KHÔNG CẤT LÊN KỆ! Độc giả {waitingName}" +
                                (string.IsNullOrEmpty(waitingPhone) ? "" : $" (SĐT: {waitingPhone})") +
                                $" đang đặt trước (mã {waitingCode}). Hệ thống đã tự động giữ sách tại quầy 48 giờ trong tab Hàng chờ & Duyệt.";
            }
            else
            {
                using var availCmd = new SqlCommand("UPDATE dbo.BookCopies SET CopyStatus = 'Available', CopyCondition = @cond WHERE BookCopyId = @copy", c, tx);
                availCmd.Parameters.AddWithValue("@cond", condition);
                availCmd.Parameters.AddWithValue("@copy", copyId);
                availCmd.ExecuteNonQuery();
            }
        }

        if (fineAmount is > 0)
        {
            string fineType = condition == "Damaged" ? "Damaged" : "Overdue";
            string reason = string.IsNullOrWhiteSpace(fineReason)
                ? (condition == "Damaged" ? "Phạt làm hư hỏng sách khi trả" : "Phạt trả sách quá hạn")
                : fineReason;
            fineCode = InsertFineInTransaction(c, tx, memberId, itemId, fineType, fineAmount.Value, reason);
        }

        tx.Commit();
        return (waitlistAlert, fineCode);
    }

    public (int ReturnedCount, List<string> WaitlistAlerts, List<string> FineCodes) ReturnBatchWithWaitlistCheck(
        IReadOnlyList<(int LoanItemId, string Condition, decimal? FineAmount, string? Reason, string? Notes)> items)
    {
        RequireStaff();
        if (items == null || items.Count == 0)
            throw new ArgumentException("Chọn ít nhất một cuốn sách đang mượn để nhận trả.");

        var alerts = new List<string>();
        var fines = new List<string>();
        int returned = 0;

        foreach (var item in items)
        {
            var (alert, fineCode) = ReturnWithWaitlistCheck(item.LoanItemId, item.Condition, item.Notes, item.FineAmount, item.Reason);
            returned++;
            if (!string.IsNullOrEmpty(alert)) alerts.Add(alert);
            if (!string.IsNullOrEmpty(fineCode)) fines.Add(fineCode);
        }

        return (returned, alerts, fines);
    }

    public (DateTime NewDue, int NewRenewalCount, int MaxRenewals) RenewLoanItem(int itemId)
    {
        RequireStaff();
        EnsureLoanHoldsTable();
        EnsureFinesAndRenewalSchema();
        ReleaseExpiredHolds();

        using var c = Connect();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);

        int bookId, memberId, loanDays, maxRenewals, renewalCount;
        DateTime currentDue;
        using (var cmd = new SqlCommand("""
            SELECT c.BookId, l.MemberId, mt.LoanPeriodDays, mt.MaxRenewals, i.RenewalCount, i.DueAt, m.MemberStatus, m.ExpiredAt
            FROM dbo.LoanItems i WITH (UPDLOCK, HOLDLOCK)
            JOIN dbo.Loans l ON l.LoanId = i.LoanId
            JOIN dbo.BookCopies c ON c.BookCopyId = i.BookCopyId
            JOIN dbo.Members m ON m.MemberId = l.MemberId
            JOIN dbo.MemberTypes mt ON mt.MemberTypeId = m.MemberTypeId
            WHERE i.LoanItemId = @id AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL;
            """, c, tx))
        {
            cmd.Parameters.AddWithValue("@id", itemId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) throw new Exception("Bản sách không còn ở trạng thái đang mượn.");
            bookId = r.GetInt32(0);
            memberId = r.GetInt32(1);
            loanDays = r.GetInt32(2);
            maxRenewals = r.GetInt32(3);
            renewalCount = r.GetInt32(4);
            currentDue = r.GetDateTime(5);
            string memberStatus = r.GetString(6);
            DateTime? expiredAt = r.IsDBNull(7) ? null : r.GetDateTime(7);
            r.Close();

            if (memberStatus != "Active" || (expiredAt.HasValue && expiredAt.Value.Date < DateTime.Today))
                throw new Exception("Thẻ độc giả không còn hiệu lực để gia hạn.");
            if (maxRenewals <= 0)
                throw new Exception("Loại độc giả này không được cấu hình quyền gia hạn (MaxRenewals = 0). Vào Danh mục → Phân loại độc giả để bật.");
            if (renewalCount >= maxRenewals)
                throw new Exception($"Bản sách này đã đạt giới hạn gia hạn ({renewalCount}/{maxRenewals} lần) — không thể gia hạn thêm.");
            if (currentDue < DateTime.Now)
                throw new Exception("Sách đã quá hạn — vui lòng thu hồi sách thay vì gia hạn.");
        }

        using (var fineCmd = new SqlCommand("SELECT COALESCE(SUM(Amount), 0) FROM dbo.Fines WHERE MemberId = @m AND FineStatus = 'Unpaid'", c, tx))
        {
            fineCmd.Parameters.AddWithValue("@m", memberId);
            decimal unpaid = Convert.ToDecimal(fineCmd.ExecuteScalar());
            if (unpaid > 0)
                throw new Exception($"Độc giả còn nợ tiền phạt {unpaid:N0} VNĐ chưa thanh toán — không thể gia hạn.");
        }

        using (var waitCmd = new SqlCommand("SELECT COUNT(*) FROM dbo.LoanHolds WHERE BookId = @book AND HoldType = 'Waitlist' AND HoldStatus = 'Waiting'", c, tx))
        {
            waitCmd.Parameters.AddWithValue("@book", bookId);
            if (Convert.ToInt32(waitCmd.ExecuteScalar()) > 0)
                throw new Exception("Không thể gia hạn vì đang có độc giả khác đặt trước đầu sách này.");
        }

        DateTime newDue = DateTime.Today.AddDays(loanDays).AddDays(1).AddTicks(-TimeSpan.TicksPerSecond);
        if (newDue <= currentDue) newDue = currentDue.AddDays(loanDays);

        using (var upd = new SqlCommand("""
            UPDATE dbo.LoanItems
            SET DueAt = @newDue,
                RenewalCount = RenewalCount + 1,
                Notes = CONCAT(COALESCE(Notes + N' | ', N''), N'Gia hạn lần ', CONVERT(nvarchar(10), RenewalCount + 1), N' đến ', CONVERT(nvarchar(10), @newDue, 103))
            WHERE LoanItemId = @id;
            """, c, tx))
        {
            upd.Parameters.AddWithValue("@newDue", newDue);
            upd.Parameters.AddWithValue("@id", itemId);
            upd.ExecuteNonQuery();
        }

        tx.Commit();
        return (newDue, renewalCount + 1, maxRenewals);
    }
}
