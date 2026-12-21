using System.Data;
using Microsoft.Data.SqlClient;

namespace SLib.DesktopApp;

public sealed partial class SqlLibrary
{
    public DataTable SearchCatalogForDesk(string keyword, bool availableOnly)
    {
        RequireStaff();
        ReleaseExpiredHolds();
        string q = "%" + keyword.Trim() + "%";
        return Query("""
            SELECT
                b.BookId,
                b.Title,
                COALESCE(b.ISBN, '') AS ISBN,
                COALESCE((
                    SELECT STRING_AGG(a.AuthorName, N', ')
                    FROM dbo.BookAuthors ba
                    JOIN dbo.Authors a ON a.AuthorId = ba.AuthorId
                    WHERE ba.BookId = b.BookId
                ), N'') AS Authors,
                b.IsActive,
                (SELECT COUNT(*) FROM dbo.BookCopies c WHERE c.BookId = b.BookId) AS TotalCopies,
                (SELECT COUNT(*) FROM dbo.BookCopies c WHERE c.BookId = b.BookId AND c.CopyStatus = 'Available' AND c.CopyCondition <> 'Damaged') AS AvailableCopies,
                (SELECT COUNT(*) FROM dbo.BookCopies c WHERE c.BookId = b.BookId AND c.CopyStatus = 'Reserved') AS ReservedCopies,
                (SELECT COUNT(*) FROM dbo.LoanHolds h WHERE h.BookId = b.BookId AND h.HoldStatus = 'Waiting' AND h.HoldType = 'Pickup' AND h.BookCopyId IS NULL) AS PendingTitleHolds,
                (SELECT COUNT(*) FROM dbo.BookCopies c WHERE c.BookId = b.BookId AND c.CopyStatus = 'OnLoan') AS OnLoanCopies,
                (
                    SELECT MIN(i.DueAt)
                    FROM dbo.LoanItems i
                    JOIN dbo.BookCopies c ON c.BookCopyId = i.BookCopyId
                    WHERE c.BookId = b.BookId AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL
                ) AS NextExpectedReturn,
                COALESCE((
                    SELECT STRING_AGG(loc.LocText, N' | ')
                    FROM (
                        SELECT DISTINCT
                            CASE
                                WHEN l.LocationId IS NULL THEN N'Chưa gán vị trí kệ'
                                ELSE CONCAT_WS(N' · ',
                                    CASE WHEN NULLIF(LTRIM(RTRIM(l.Floor)), N'') IS NOT NULL THEN N'Tầng ' + l.Floor END,
                                    CASE WHEN NULLIF(LTRIM(RTRIM(l.Room)), N'') IS NOT NULL THEN N'Phòng ' + l.Room END,
                                    CASE WHEN NULLIF(LTRIM(RTRIM(l.Shelf)), N'') IS NOT NULL THEN N'Kệ ' + l.Shelf END,
                                    NULLIF(LTRIM(RTRIM(l.LocationName)), N'')
                                )
                            END AS LocText
                        FROM dbo.BookCopies c
                        LEFT JOIN dbo.Locations l ON l.LocationId = c.LocationId
                        WHERE c.BookId = b.BookId AND c.CopyStatus = 'Available' AND c.CopyCondition <> 'Damaged'
                    ) loc
                ), N'') AS AvailableLocations
            FROM dbo.Books b
            WHERE (
                @empty = 1
                OR b.Title LIKE @q
                OR COALESCE(b.ISBN, '') LIKE @q
                OR CONVERT(nvarchar(20), b.BookId) = @raw
                OR EXISTS (
                    SELECT 1
                    FROM dbo.BookAuthors ba
                    JOIN dbo.Authors a ON a.AuthorId = ba.AuthorId
                    WHERE ba.BookId = b.BookId AND a.AuthorName LIKE @q
                )
                OR EXISTS (
                    SELECT 1
                    FROM dbo.BookCopies c
                    WHERE c.BookId = b.BookId AND c.Barcode LIKE @q
                )
            )
            AND (
                @availableOnly = 0
                OR (b.IsActive = 1 AND (
                    (SELECT COUNT(*) FROM dbo.BookCopies c WHERE c.BookId = b.BookId AND c.CopyStatus = 'Available' AND c.CopyCondition <> 'Damaged')
                    - (SELECT COUNT(*) FROM dbo.LoanHolds h WHERE h.BookId = b.BookId AND h.HoldStatus = 'Waiting' AND h.HoldType = 'Pickup' AND h.BookCopyId IS NULL)
                ) > 0)
            )
            ORDER BY
                CASE WHEN b.IsActive = 1 THEN 0 ELSE 1 END,
                (
                    (SELECT COUNT(*) FROM dbo.BookCopies c WHERE c.BookId = b.BookId AND c.CopyStatus = 'Available' AND c.CopyCondition <> 'Damaged')
                    - (SELECT COUNT(*) FROM dbo.LoanHolds h WHERE h.BookId = b.BookId AND h.HoldStatus = 'Waiting' AND h.HoldType = 'Pickup' AND h.BookCopyId IS NULL)
                ) DESC,
                b.Title ASC;
            """,
            new SqlParameter("@empty", string.IsNullOrWhiteSpace(keyword) ? 1 : 0),
            new SqlParameter("@q", q),
            new SqlParameter("@raw", keyword.Trim()),
            new SqlParameter("@availableOnly", availableOnly ? 1 : 0));
    }

    public DataTable GetCopiesWithLocation(int bookId)
    {
        RequireStaff();
        return Query("""
            SELECT
                c.BookCopyId,
                c.BookId,
                b.Title,
                b.IsActive AS BookIsActive,
                c.Barcode,
                COALESCE(l.Floor, N'—') AS Floor,
                COALESCE(l.Room, N'—') AS Room,
                COALESCE(l.Shelf, N'—') AS Shelf,
                COALESCE(l.LocationName, N'Chưa gán vị trí') AS LocationName,
                CASE
                    WHEN l.LocationId IS NULL THEN N'Chưa gán vị trí kệ'
                    ELSE CONCAT_WS(N' · ',
                        CASE WHEN NULLIF(LTRIM(RTRIM(l.Floor)), N'') IS NOT NULL THEN N'Tầng ' + l.Floor END,
                        CASE WHEN NULLIF(LTRIM(RTRIM(l.Room)), N'') IS NOT NULL THEN N'Phòng ' + l.Room END,
                        CASE WHEN NULLIF(LTRIM(RTRIM(l.Shelf)), N'') IS NOT NULL THEN N'Kệ ' + l.Shelf END,
                        NULLIF(LTRIM(RTRIM(l.LocationName)), N'')
                    )
                END AS LocationDisplay,
                c.CopyCondition,
                c.CopyStatus,
                activeLoan.DueAt,
                activeLoan.BorrowerName
            FROM dbo.BookCopies c
            JOIN dbo.Books b ON b.BookId = c.BookId
            LEFT JOIN dbo.Locations l ON l.LocationId = c.LocationId
            OUTER APPLY (
                SELECT TOP 1 i.DueAt, m.FullName AS BorrowerName
                FROM dbo.LoanItems i
                JOIN dbo.Loans ln ON ln.LoanId = i.LoanId
                JOIN dbo.Members m ON m.MemberId = ln.MemberId
                WHERE i.BookCopyId = c.BookCopyId AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL
                ORDER BY i.LoanItemId DESC
            ) activeLoan
            WHERE c.BookId = @bookId
            ORDER BY
                CASE c.CopyStatus WHEN 'Available' THEN 0 WHEN 'Reserved' THEN 1 WHEN 'OnLoan' THEN 2 ELSE 3 END,
                l.Floor, l.Room, l.Shelf, c.Barcode;
            """, new SqlParameter("@bookId", bookId));
    }

    public DataRow? FindCopyByBarcode(string barcode)
    {
        RequireStaff();
        var table = Query("""
            SELECT TOP 1
                c.BookCopyId,
                c.BookId,
                b.Title,
                b.IsActive AS BookIsActive,
                c.Barcode,
                c.CopyCondition,
                c.CopyStatus,
                CASE
                    WHEN l.LocationId IS NULL THEN N'Chưa gán vị trí kệ'
                    ELSE CONCAT_WS(N' · ',
                        CASE WHEN NULLIF(LTRIM(RTRIM(l.Floor)), N'') IS NOT NULL THEN N'Tầng ' + l.Floor END,
                        CASE WHEN NULLIF(LTRIM(RTRIM(l.Room)), N'') IS NOT NULL THEN N'Phòng ' + l.Room END,
                        CASE WHEN NULLIF(LTRIM(RTRIM(l.Shelf)), N'') IS NOT NULL THEN N'Kệ ' + l.Shelf END,
                        NULLIF(LTRIM(RTRIM(l.LocationName)), N'')
                    )
                END AS LocationDisplay,
                activeLoan.DueAt,
                activeLoan.BorrowerName
            FROM dbo.BookCopies c
            JOIN dbo.Books b ON b.BookId = c.BookId
            LEFT JOIN dbo.Locations l ON l.LocationId = c.LocationId
            OUTER APPLY (
                SELECT TOP 1 i.DueAt, m.FullName AS BorrowerName
                FROM dbo.LoanItems i
                JOIN dbo.Loans ln ON ln.LoanId = i.LoanId
                JOIN dbo.Members m ON m.MemberId = ln.MemberId
                WHERE i.BookCopyId = c.BookCopyId AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL
                ORDER BY i.LoanItemId DESC
            ) activeLoan
            WHERE c.Barcode = @barcode;
            """, new SqlParameter("@barcode", barcode.Trim()));
        return table.Rows.Count == 1 ? table.Rows[0] : null;
    }

    public DataTable ListMembersForDesk(string keyword)
    {
        RequireStaff();
        ReleaseExpiredHolds();
        EnsureFinesAndRenewalSchema();
        string q = "%" + keyword.Trim() + "%";
        return Query("""
            SELECT
                m.MemberId,
                m.MemberCode,
                m.FullName,
                COALESCE(m.Phone, '') AS Phone,
                mt.TypeName,
                mt.IsActive AS TypeActive,
                mt.MaxActiveLoans,
                mt.LoanPeriodDays,
                m.ExpiredAt,
                m.MemberStatus,
                (
                    SELECT COUNT(*)
                    FROM dbo.LoanItems i
                    JOIN dbo.Loans l ON l.LoanId = i.LoanId
                    WHERE l.MemberId = m.MemberId AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL
                ) AS ActiveLoans,
                (
                    SELECT COUNT(*)
                    FROM dbo.LoanHolds h
                    WHERE h.MemberId = m.MemberId AND h.HoldStatus = 'Waiting'
                ) AS ActiveHolds,
                (
                    SELECT COUNT(*)
                    FROM dbo.LoanItems i
                    JOIN dbo.Loans l ON l.LoanId = i.LoanId
                    WHERE l.MemberId = m.MemberId AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL AND i.DueAt < SYSDATETIME()
                ) AS OverdueLoans,
                COALESCE((
                    SELECT SUM(f.Amount)
                    FROM dbo.Fines f
                    WHERE f.MemberId = m.MemberId AND f.FineStatus = 'Unpaid'
                ), 0) AS UnpaidFines
            FROM dbo.Members m
            JOIN dbo.MemberTypes mt ON mt.MemberTypeId = m.MemberTypeId
            WHERE @empty = 1
               OR m.MemberCode LIKE @q
               OR m.FullName LIKE @q
               OR COALESCE(m.Phone, '') LIKE @q
            ORDER BY
                CASE WHEN m.MemberStatus = 'Active' AND (m.ExpiredAt IS NULL OR m.ExpiredAt >= CONVERT(date, GETDATE())) THEN 0 ELSE 1 END,
                m.FullName;
            """,
            new SqlParameter("@empty", string.IsNullOrWhiteSpace(keyword) ? 1 : 0),
            new SqlParameter("@q", q));
    }

    public HashSet<int> GetMemberActiveBookIds(int memberId)
    {
        RequireStaff();
        return Query("""
            SELECT DISTINCT c.BookId
            FROM dbo.LoanItems i
            JOIN dbo.Loans l ON l.LoanId = i.LoanId
            JOIN dbo.BookCopies c ON c.BookCopyId = i.BookCopyId
            WHERE l.MemberId = @memberId AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL;
            """, new SqlParameter("@memberId", memberId))
            .Rows.Cast<DataRow>().Select(r => r.Field<int>("BookId")).ToHashSet();
    }

    public string BorrowMany(int memberId, IReadOnlyList<int> copyIds, DateTime due, string? notes)
    {
        RequireStaff();
        ReleaseExpiredHolds();
        var ids = copyIds.Distinct().ToArray();
        if (ids.Length == 0) throw new ArgumentException("Chọn ít nhất một bản sách để lập phiếu mượn.");

        using var c = Connect();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        object? Scalar(string sql, params SqlParameter[] p)
        {
            using var cmd = new SqlCommand(sql, c, tx);
            cmd.Parameters.AddRange(p);
            return cmd.ExecuteScalar();
        }

        var copyBooks = new List<(int CopyId, int BookId, string Title)>();
        foreach (int copyId in ids)
        {
            using var cmd = new SqlCommand("""
                SELECT c.BookCopyId, c.BookId, b.Title
                FROM dbo.BookCopies c WITH (UPDLOCK, HOLDLOCK)
                JOIN dbo.Books b ON b.BookId = c.BookId
                WHERE c.BookCopyId = @id
                  AND c.CopyStatus = 'Available'
                  AND c.CopyCondition <> 'Damaged'
                  AND b.IsActive = 1
                """, c, tx);
            cmd.Parameters.AddWithValue("@id", copyId);
            using var r = cmd.ExecuteReader();
            if (!r.Read())
                throw new Exception($"Bản sách #{copyId} không còn sẵn sàng (đã có người mượn, hư hỏng hoặc đầu sách ngừng hoạt động). Hãy làm mới kho.");
            copyBooks.Add((r.GetInt32(0), r.GetInt32(1), r.GetString(2)));
        }

        var ownHoldMatches = new Dictionary<int, int>();
        foreach (var grp in copyBooks.GroupBy(x => x.BookId))
        {
            int bookId = grp.Key;
            string title = grp.First().Title;
            var bookCopyList = grp.ToList();

            var ownHoldIds = new List<int>();
            using (var hCmd = new SqlCommand("""
                SELECT HoldId
                FROM dbo.LoanHolds WITH (UPDLOCK, HOLDLOCK)
                WHERE MemberId = @m AND BookId = @b AND HoldStatus = 'Waiting' AND HoldType = 'Pickup' AND BookCopyId IS NULL
                ORDER BY CreatedAt ASC, HoldId ASC
                """, c, tx))
            {
                hCmd.Parameters.AddWithValue("@m", memberId);
                hCmd.Parameters.AddWithValue("@b", bookId);
                using var hr = hCmd.ExecuteReader();
                while (hr.Read()) ownHoldIds.Add(hr.GetInt32(0));
            }

            int matchCount = Math.Min(ownHoldIds.Count, bookCopyList.Count);
            for (int i = 0; i < matchCount; i++)
                ownHoldMatches[bookCopyList[i].CopyId] = ownHoldIds[i];

            int availForBook = Convert.ToInt32(Scalar("""
                SELECT COUNT(*) FROM dbo.BookCopies WITH (UPDLOCK, HOLDLOCK)
                WHERE BookId = @b AND CopyStatus = 'Available' AND CopyCondition <> 'Damaged'
                """, new SqlParameter("@b", bookId)));
            int otherHolds = Convert.ToInt32(Scalar("""
                SELECT COUNT(*) FROM dbo.LoanHolds WITH (UPDLOCK, HOLDLOCK)
                WHERE BookId = @b AND HoldStatus = 'Waiting' AND HoldType = 'Pickup' AND BookCopyId IS NULL AND MemberId <> @m
                """, new SqlParameter("@b", bookId), new SqlParameter("@m", memberId)));

            int extraNeeded = bookCopyList.Count - matchCount;
            if (availForBook - otherHolds - matchCount < extraNeeded)
                throw new Exception($"Đầu sách “{title}” hiện có {otherHolds} suất đang được độc giả khác tạm giữ đi lấy trong Hàng chờ. Hãy kiểm tra tab Hàng chờ & Duyệt.");
        }

        ValidateMemberForHoldOrBorrow(Scalar, memberId, ids.Length, ownHoldMatches.Count);

        int days = Convert.ToInt32(Scalar("""
            SELECT mt.LoanPeriodDays
            FROM dbo.Members m
            JOIN dbo.MemberTypes mt ON mt.MemberTypeId = m.MemberTypeId
            WHERE m.MemberId = @id
            """, new SqlParameter("@id", memberId)));

        if (due.Date < DateTime.Today || (due.Date - DateTime.Today).Days > days)
            throw new Exception($"Hạn trả phải nằm trong khoảng hôm nay đến {days} ngày theo loại độc giả.");

        string loanCode = "PM" + DateTime.Now.ToString("yyMMddHHmmss") + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        int loanId = Convert.ToInt32(Scalar(
            "INSERT dbo.Loans(LoanCode, MemberId, Notes) OUTPUT INSERTED.LoanId VALUES(@code, @member, @notes)",
            new SqlParameter("@code", loanCode),
            new SqlParameter("@member", memberId),
            new SqlParameter("@notes", string.IsNullOrWhiteSpace(notes) ? DBNull.Value : notes.Trim()))!);

        DateTime dueAt = due.Date.AddDays(1).AddTicks(-TimeSpan.TicksPerSecond);
        foreach (int copyId in ids)
        {
            Scalar("""
                INSERT dbo.LoanItems(LoanId, BookCopyId, DueAt) VALUES(@loan, @copy, @due);
                UPDATE dbo.BookCopies SET CopyStatus = 'OnLoan' WHERE BookCopyId = @copy;
                """,
                new SqlParameter("@loan", loanId),
                new SqlParameter("@copy", copyId),
                new SqlParameter("@due", dueAt));

            if (ownHoldMatches.TryGetValue(copyId, out int holdId))
            {
                Scalar("UPDATE dbo.LoanHolds SET HoldStatus = 'Approved', BookCopyId = @copy WHERE HoldId = @hold",
                    new SqlParameter("@copy", copyId),
                    new SqlParameter("@hold", holdId));
            }
        }

        tx.Commit();
        return loanCode;
    }

    public DataTable ListLoansSummary()
    {
        RequireStaff();
        return Query("""
            SELECT
                l.LoanCode AS [Mã phiếu],
                m.MemberCode AS [Mã thẻ],
                m.FullName AS [Độc giả],
                (SELECT COUNT(*) FROM dbo.LoanItems i WHERE i.LoanId = l.LoanId) AS [Tổng số cuốn],
                (SELECT COUNT(*) FROM dbo.LoanItems i WHERE i.LoanId = l.LoanId AND i.ReturnedAt IS NULL AND i.ItemStatus = 'Borrowed') AS [Đang giữ],
                l.BorrowedAt AS [Ngày mượn],
                (SELECT MIN(i.DueAt) FROM dbo.LoanItems i WHERE i.LoanId = l.LoanId AND i.ReturnedAt IS NULL AND i.ItemStatus = 'Borrowed') AS [Hạn trả gần nhất],
                l.LoanStatus AS [LoanStatus],
                COALESCE(l.Notes, N'') AS [Ghi chú]
            FROM dbo.Loans l
            JOIN dbo.Members m ON m.MemberId = l.MemberId
            ORDER BY l.BorrowedAt DESC, l.LoanId DESC;
            """);
    }

    public DataTable ListReturnDeskItems(string mode)
    {
        RequireStaff();
        EnsureFinesAndRenewalSchema();
        string where = mode switch
        {
            "Overdue" => "WHERE i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL AND i.DueAt < SYSDATETIME()",
            "All" => "",
            _ => "WHERE i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL"
        };
        return Query($"""
            SELECT
                i.LoanItemId,
                c.AcquisitionPrice,
                l.LoanCode AS [Mã phiếu],
                m.MemberCode AS [Mã thẻ],
                m.FullName AS [Độc giả],
                COALESCE(m.Phone, '') AS [Điện thoại],
                b.Title AS [Tên sách],
                c.Barcode AS [Mã vạch],
                CASE
                    WHEN loc.LocationId IS NULL THEN N'Chưa gán vị trí kệ'
                    ELSE CONCAT_WS(N' · ',
                        CASE WHEN NULLIF(LTRIM(RTRIM(loc.Floor)), N'') IS NOT NULL THEN N'Tầng ' + loc.Floor END,
                        CASE WHEN NULLIF(LTRIM(RTRIM(loc.Room)), N'') IS NOT NULL THEN N'Phòng ' + loc.Room END,
                        CASE WHEN NULLIF(LTRIM(RTRIM(loc.Shelf)), N'') IS NOT NULL THEN N'Kệ ' + loc.Shelf END
                    )
                END AS [Vị trí cất kệ],
                l.BorrowedAt AS [Ngày mượn],
                i.DueAt AS [Hạn trả],
                CONCAT(i.RenewalCount, N'/', mt.MaxRenewals) AS [Gia hạn],
                CASE
                    WHEN i.ReturnedAt IS NULL AND i.ItemStatus = 'Borrowed' AND i.DueAt < SYSDATETIME()
                        THEN DATEDIFF(DAY, CONVERT(date, i.DueAt), CONVERT(date, SYSDATETIME()))
                    ELSE 0
                END AS [Trễ (ngày)],
                i.ReturnedAt AS [Ngày trả],
                i.ItemStatus,
                i.ReturnCondition
            FROM dbo.LoanItems i
            JOIN dbo.Loans l ON l.LoanId = i.LoanId
            JOIN dbo.Members m ON m.MemberId = l.MemberId
            JOIN dbo.MemberTypes mt ON mt.MemberTypeId = m.MemberTypeId
            JOIN dbo.BookCopies c ON c.BookCopyId = i.BookCopyId
            JOIN dbo.Books b ON b.BookId = c.BookId
            LEFT JOIN dbo.Locations loc ON loc.LocationId = c.LocationId
            {where}
            ORDER BY
                CASE WHEN i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL AND i.DueAt < SYSDATETIME() THEN 0
                     WHEN i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL THEN 1
                     ELSE 2 END,
                i.DueAt ASC;
            """);
    }

    public void ReturnWithNotes(int itemId, string condition, string? notes)
    {
        RequireStaff();
        if (!new[] { "New", "Good", "Fair", "Damaged" }.Contains(condition))
            throw new Exception("Tình trạng sách không hợp lệ.");

        using var c = Connect();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        using var cmd = new SqlCommand("""
            DECLARE @copy int, @loan int;
            SELECT @copy = BookCopyId, @loan = LoanId
            FROM dbo.LoanItems WITH (UPDLOCK, HOLDLOCK)
            WHERE LoanItemId = @id AND ItemStatus = 'Borrowed' AND ReturnedAt IS NULL;
            IF @copy IS NULL THROW 50001, N'Bản sách này không còn ở trạng thái đang mượn.', 1;

            UPDATE dbo.LoanItems
            SET ItemStatus = 'Returned',
                ReturnedAt = SYSDATETIME(),
                ReturnCondition = @condition,
                Notes = COALESCE(NULLIF(@notes, N''), Notes)
            WHERE LoanItemId = @id;

            UPDATE dbo.BookCopies
            SET CopyStatus = CASE WHEN @condition = 'Damaged' THEN 'Withdrawn' ELSE 'Available' END,
                CopyCondition = @condition
            WHERE BookCopyId = @copy;

            IF NOT EXISTS (SELECT 1 FROM dbo.LoanItems WHERE LoanId = @loan AND ReturnedAt IS NULL)
                UPDATE dbo.Loans SET LoanStatus = 'Completed' WHERE LoanId = @loan;
            """, c, tx);
        cmd.Parameters.AddWithValue("@id", itemId);
        cmd.Parameters.AddWithValue("@condition", condition);
        cmd.Parameters.AddWithValue("@notes", (notes ?? "").Trim());
        cmd.ExecuteNonQuery();
        tx.Commit();
    }

    public string? ReportLost(int itemId, string? notes, decimal? fineAmount = null)
    {
        RequireStaff();
        EnsureFinesAndRenewalSchema();
        if (fineAmount is < 0) throw new ArgumentException("Số tiền đền bù không được âm.");

        using var c = Connect();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        int copyId, loanId, memberId;
        using (var getCmd = new SqlCommand("""
            SELECT i.BookCopyId, i.LoanId, l.MemberId
            FROM dbo.LoanItems i WITH (UPDLOCK, HOLDLOCK)
            JOIN dbo.Loans l ON l.LoanId = i.LoanId
            WHERE i.LoanItemId = @id AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL;
            """, c, tx))
        {
            getCmd.Parameters.AddWithValue("@id", itemId);
            using var r = getCmd.ExecuteReader();
            if (!r.Read()) throw new Exception("Bản sách này không còn ở trạng thái đang mượn.");
            copyId = r.GetInt32(0);
            loanId = r.GetInt32(1);
            memberId = r.GetInt32(2);
        }

        using (var cmd = new SqlCommand("""
            UPDATE dbo.LoanItems
            SET ItemStatus = 'Lost',
                ReturnedAt = SYSDATETIME(),
                Notes = COALESCE(NULLIF(@notes, N''), N'Báo mất sách tại quầy')
            WHERE LoanItemId = @id;

            UPDATE dbo.BookCopies SET CopyStatus = 'Lost' WHERE BookCopyId = @copy;

            IF NOT EXISTS (SELECT 1 FROM dbo.LoanItems WHERE LoanId = @loan AND ReturnedAt IS NULL)
                UPDATE dbo.Loans SET LoanStatus = 'Completed' WHERE LoanId = @loan;
            """, c, tx))
        {
            cmd.Parameters.AddWithValue("@id", itemId);
            cmd.Parameters.AddWithValue("@copy", copyId);
            cmd.Parameters.AddWithValue("@loan", loanId);
            cmd.Parameters.AddWithValue("@notes", (notes ?? "").Trim());
            cmd.ExecuteNonQuery();
        }

        string? fineCode = null;
        if (fineAmount is > 0)
        {
            string reason = string.IsNullOrWhiteSpace(notes) ? "Đền bù làm mất sách" : $"Đền bù mất sách: {notes.Trim()}";
            fineCode = InsertFineInTransaction(c, tx, memberId, itemId, "Lost", fineAmount.Value, reason);
        }

        tx.Commit();
        return fineCode;
    }
}
