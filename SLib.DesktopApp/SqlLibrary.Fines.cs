using System.Data;
using Microsoft.Data.SqlClient;

namespace SLib.DesktopApp;

public sealed partial class SqlLibrary
{
    public static decimal DefaultOverdueFinePerDay { get; set; } = 5000m;
    public static decimal DefaultDamagedFineFallback { get; set; } = 50000m;
    public static decimal DefaultLostFineFallback { get; set; } = 100000m;

    public void EnsureFinesAndRenewalSchema()
    {
        RequireStaff();
        Query("""
            IF COL_LENGTH('dbo.LoanItems', 'RenewalCount') IS NULL
                ALTER TABLE dbo.LoanItems ADD RenewalCount INT NOT NULL CONSTRAINT DF_LoanItems_RenewalCount DEFAULT (0);

            IF OBJECT_ID('dbo.Fines', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Fines
                (
                    FineId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Fines PRIMARY KEY,
                    FineCode    VARCHAR(30) NOT NULL CONSTRAINT UQ_Fines_Code UNIQUE,
                    MemberId    INT NOT NULL CONSTRAINT FK_Fines_Members REFERENCES dbo.Members(MemberId),
                    LoanItemId  INT NULL CONSTRAINT FK_Fines_LoanItems REFERENCES dbo.LoanItems(LoanItemId),
                    FineType    VARCHAR(20) NOT NULL CONSTRAINT CK_Fines_Type CHECK (FineType IN ('Overdue', 'Damaged', 'Lost', 'Other')),
                    Amount      DECIMAL(18,2) NOT NULL CONSTRAINT CK_Fines_Amount CHECK (Amount > 0),
                    FineStatus  VARCHAR(20) NOT NULL CONSTRAINT DF_Fines_Status DEFAULT ('Unpaid')
                                    CONSTRAINT CK_Fines_Status CHECK (FineStatus IN ('Unpaid', 'Paid', 'Waived')),
                    CreatedAt   DATETIME2(0) NOT NULL CONSTRAINT DF_Fines_CreatedAt DEFAULT (SYSDATETIME()),
                    PaidAt      DATETIME2(0) NULL,
                    Reason      NVARCHAR(500) NULL,
                    CONSTRAINT CK_Fines_PaidAt CHECK (
                        (FineStatus = 'Unpaid' AND PaidAt IS NULL)
                        OR (FineStatus IN ('Paid', 'Waived') AND PaidAt IS NOT NULL)
                    )
                );
                CREATE INDEX IX_Fines_Member_Status ON dbo.Fines(MemberId, FineStatus);
                CREATE INDEX IX_Fines_Status_Created ON dbo.Fines(FineStatus, CreatedAt DESC);
            END
            """);
    }

    public static decimal SuggestFineAmount(int lateDays, string condition, decimal? acquisitionPrice)
    {
        decimal overdue = lateDays > 0 ? lateDays * DefaultOverdueFinePerDay : 0m;
        decimal damage = condition == "Damaged"
            ? (acquisitionPrice is > 0 ? Math.Round(acquisitionPrice.Value * 0.5m, 0) : DefaultDamagedFineFallback)
            : 0m;
        return overdue + damage;
    }

    public static decimal SuggestLostFineAmount(decimal? acquisitionPrice)
        => acquisitionPrice is > 0 ? acquisitionPrice.Value : DefaultLostFineFallback;

    public DataTable ListFines(string mode)
    {
        RequireStaff();
        EnsureFinesAndRenewalSchema();
        string where = mode switch
        {
            "Unpaid" => "WHERE f.FineStatus = 'Unpaid'",
            "Paid" => "WHERE f.FineStatus IN ('Paid', 'Waived')",
            _ => ""
        };
        return Query($"""
            SELECT
                f.FineId,
                f.FineCode AS [Mã phạt],
                m.MemberCode AS [Mã thẻ],
                m.FullName AS [Độc giả],
                COALESCE(m.Phone, '') AS [Điện thoại],
                CASE f.FineType
                    WHEN 'Overdue' THEN N'Trả quá hạn'
                    WHEN 'Damaged' THEN N'Làm hư hỏng'
                    WHEN 'Lost' THEN N'Làm mất sách'
                    ELSE N'Phạt khác'
                END AS [Loại phạt],
                COALESCE(b.Title, N'—') AS [Sách liên quan],
                f.Amount AS [Số tiền (VNĐ)],
                f.FineStatus,
                f.CreatedAt AS [Ngày lập],
                f.PaidAt AS [Ngày xử lý],
                COALESCE(f.Reason, N'') AS [Lý do / Ghi chú]
            FROM dbo.Fines f
            JOIN dbo.Members m ON m.MemberId = f.MemberId
            LEFT JOIN dbo.LoanItems i ON i.LoanItemId = f.LoanItemId
            LEFT JOIN dbo.BookCopies c ON c.BookCopyId = i.BookCopyId
            LEFT JOIN dbo.Books b ON b.BookId = c.BookId
            {where}
            ORDER BY
                CASE f.FineStatus WHEN 'Unpaid' THEN 0 ELSE 1 END,
                f.CreatedAt DESC, f.FineId DESC;
            """);
    }

    public (decimal UnpaidTotal, int UnpaidCount, decimal PaidTotal, decimal WaivedTotal) GetFineTotals()
    {
        RequireStaff();
        EnsureFinesAndRenewalSchema();
        var t = Query("""
            SELECT
                COALESCE(SUM(CASE WHEN FineStatus = 'Unpaid' THEN Amount ELSE 0 END), 0) AS UnpaidTotal,
                COALESCE(SUM(CASE WHEN FineStatus = 'Unpaid' THEN 1 ELSE 0 END), 0) AS UnpaidCount,
                COALESCE(SUM(CASE WHEN FineStatus = 'Paid' THEN Amount ELSE 0 END), 0) AS PaidTotal,
                COALESCE(SUM(CASE WHEN FineStatus = 'Waived' THEN Amount ELSE 0 END), 0) AS WaivedTotal
            FROM dbo.Fines;
            """);
        var r = t.Rows[0];
        return (
            Convert.ToDecimal(r["UnpaidTotal"]),
            Convert.ToInt32(r["UnpaidCount"]),
            Convert.ToDecimal(r["PaidTotal"]),
            Convert.ToDecimal(r["WaivedTotal"]));
    }

    public string CreateManualFine(int memberId, string fineType, decimal amount, string reason)
    {
        RequireStaff();
        EnsureFinesAndRenewalSchema();
        if (amount <= 0) throw new ArgumentException("Số tiền phạt phải lớn hơn 0.");
        if (!new[] { "Overdue", "Damaged", "Lost", "Other" }.Contains(fineType))
            throw new ArgumentException("Loại phạt không hợp lệ.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Vui lòng nhập lý do lập phiếu phạt.");

        string code = "FP" + DateTime.Now.ToString("yyMMddHHmmss") + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        Query("""
            INSERT dbo.Fines (FineCode, MemberId, LoanItemId, FineType, Amount, Reason)
            VALUES (@code, @member, NULL, @type, @amount, @reason);
            """,
            new SqlParameter("@code", code),
            new SqlParameter("@member", memberId),
            new SqlParameter("@type", fineType),
            new SqlParameter("@amount", amount),
            new SqlParameter("@reason", reason.Trim()));
        return code;
    }

    public void PayFine(int fineId, string? note)
    {
        RequireStaff();
        EnsureFinesAndRenewalSchema();
        using var c = Connect();
        using var cmd = new SqlCommand("""
            UPDATE dbo.Fines
            SET FineStatus = 'Paid',
                PaidAt = SYSDATETIME(),
                Reason = CASE WHEN NULLIF(@note, N'') IS NOT NULL THEN CONCAT(COALESCE(Reason + N' | ', N''), N'Đã thu: ', @note) ELSE Reason END
            WHERE FineId = @id AND FineStatus = 'Unpaid';
            IF @@ROWCOUNT = 0 THROW 50001, N'Khoản phạt này đã được thanh toán hoặc miễn giảm trước đó.', 1;
            """, c);
        cmd.Parameters.AddWithValue("@id", fineId);
        cmd.Parameters.AddWithValue("@note", (note ?? "").Trim());
        cmd.ExecuteNonQuery();
    }

    public (int PaidCount, decimal TotalAmount, string MemberName, string MemberCode, List<(string FineCode, string FineType, decimal Amount, string Reason)> Items) PayFinesBatch(
        IReadOnlyList<int> fineIds, string? note)
    {
        RequireStaff();
        EnsureFinesAndRenewalSchema();
        var ids = fineIds.Distinct().ToArray();
        if (ids.Length == 0) throw new ArgumentException("Chọn ít nhất một phiếu phạt chưa thanh toán.");

        using var c = Connect();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);

        int? memberId = null;
        string memberName = "", memberCode = "";
        decimal total = 0m;
        var items = new List<(string FineCode, string FineType, decimal Amount, string Reason)>();

        foreach (int id in ids)
        {
            using var get = new SqlCommand("""
                SELECT f.MemberId, m.FullName, m.MemberCode, f.FineCode, f.FineType, f.Amount, f.FineStatus, COALESCE(f.Reason, N'')
                FROM dbo.Fines f WITH (UPDLOCK, HOLDLOCK)
                JOIN dbo.Members m ON m.MemberId = f.MemberId
                WHERE f.FineId = @id
                """, c, tx);
            get.Parameters.AddWithValue("@id", id);
            using var r = get.ExecuteReader();
            if (!r.Read()) throw new Exception($"Không tìm thấy phiếu phạt #{id}.");
            if (r.GetString(6) != "Unpaid") throw new Exception("Có phiếu phạt đã được thanh toán hoặc miễn giảm trước đó.");
            int mid = r.GetInt32(0);
            if (memberId.HasValue && memberId.Value != mid)
                throw new Exception("Chỉ có thể thu gộp các phiếu phạt của cùng một độc giả trong cùng một biên lai.");
            memberId = mid;
            memberName = r.GetString(1);
            memberCode = r.GetString(2);
            decimal amt = r.GetDecimal(5);
            total += amt;
            items.Add((r.GetString(3), r.GetString(4), amt, r.GetString(7)));
        }

        using (var upd = new SqlCommand("""
            UPDATE dbo.Fines
            SET FineStatus = 'Paid',
                PaidAt = SYSDATETIME(),
                Reason = CASE WHEN NULLIF(@note, N'') IS NOT NULL THEN CONCAT(COALESCE(Reason + N' | ', N''), N'Đã thu: ', @note) ELSE Reason END
            WHERE FineId = @id AND FineStatus = 'Unpaid';
            """, c, tx))
        {
            var idParam = upd.Parameters.Add("@id", SqlDbType.Int);
            upd.Parameters.AddWithValue("@note", (note ?? "").Trim());
            foreach (int id in ids)
            {
                idParam.Value = id;
                if (upd.ExecuteNonQuery() != 1)
                    throw new Exception("Dữ liệu phiếu phạt đã thay đổi. Hãy làm mới danh sách.");
            }
        }

        tx.Commit();
        return (ids.Length, total, memberName, memberCode, items);
    }

    public void WaiveFine(int fineId, string reason)
    {
        RequireStaff();
        EnsureFinesAndRenewalSchema();
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Vui lòng nhập lý do miễn giảm tiền phạt.");

        using var c = Connect();
        using var cmd = new SqlCommand("""
            UPDATE dbo.Fines
            SET FineStatus = 'Waived',
                PaidAt = SYSDATETIME(),
                Reason = CONCAT(COALESCE(Reason + N' | ', N''), N'Miễn giảm: ', @reason)
            WHERE FineId = @id AND FineStatus = 'Unpaid';
            IF @@ROWCOUNT = 0 THROW 50001, N'Khoản phạt này đã được xử lý trước đó.', 1;
            """, c);
        cmd.Parameters.AddWithValue("@id", fineId);
        cmd.Parameters.AddWithValue("@reason", reason.Trim());
        cmd.ExecuteNonQuery();
    }

    internal static string InsertFineInTransaction(
        SqlConnection c, SqlTransaction tx, int memberId, int? loanItemId, string fineType, decimal amount, string reason)
    {
        string code = "FP" + DateTime.Now.ToString("yyMMddHHmmss") + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        using var cmd = new SqlCommand("""
            INSERT dbo.Fines (FineCode, MemberId, LoanItemId, FineType, Amount, Reason)
            VALUES (@code, @member, @item, @type, @amount, @reason);
            """, c, tx);
        cmd.Parameters.AddWithValue("@code", code);
        cmd.Parameters.AddWithValue("@member", memberId);
        cmd.Parameters.AddWithValue("@item", (object?)loanItemId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@type", fineType);
        var amt = cmd.Parameters.Add("@amount", SqlDbType.Decimal);
        amt.Precision = 18;
        amt.Scale = 2;
        amt.Value = amount;
        cmd.Parameters.AddWithValue("@reason", reason.Trim());
        cmd.ExecuteNonQuery();
        return code;
    }

    void ValidateDomainConstraintsBeforeSave(SqlConnection c, string table, Dictionary<string, object?> values, DataRow? original)
    {
        if (table == "Categories" && original != null && values.TryGetValue("ParentCategoryId", out var parentObj) && parentObj is int parentId)
        {
            int selfId = Convert.ToInt32(original["CategoryId"]);
            if (parentId == selfId)
                throw new Exception("Thể loại không thể tự làm thể loại cha của chính mình.");
            using var cmd = new SqlCommand("""
                WITH Ancestors AS (
                    SELECT CategoryId, ParentCategoryId FROM dbo.Categories WHERE CategoryId = @parent
                    UNION ALL
                    SELECT cat.CategoryId, cat.ParentCategoryId
                    FROM dbo.Categories cat
                    JOIN Ancestors a ON cat.CategoryId = a.ParentCategoryId
                )
                SELECT COUNT(*) FROM Ancestors WHERE CategoryId = @self
                OPTION (MAXRECURSION 100);
                """, c);
            cmd.Parameters.AddWithValue("@parent", parentId);
            cmd.Parameters.AddWithValue("@self", selfId);
            if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                throw new Exception("Không thể chọn thể loại con làm thể loại cha vì sẽ tạo vòng lặp vô hạn.");
        }

        if (table == "Members" && original != null && values.TryGetValue("MemberStatus", out var stObj) && stObj?.ToString() == "Closed")
        {
            int memberId = Convert.ToInt32(original["MemberId"]);
            EnsureMemberHasNoOpenObligations(c, memberId, "đóng thẻ");
        }
    }

    void EnsureMemberHasNoOpenObligations(SqlConnection c, int memberId, string actionLabel)
    {
        using (var loanCmd = new SqlCommand("""
            SELECT COUNT(*) FROM dbo.LoanItems i JOIN dbo.Loans l ON l.LoanId = i.LoanId
            WHERE l.MemberId = @m AND i.ItemStatus = 'Borrowed' AND i.ReturnedAt IS NULL
            """, c))
        {
            loanCmd.Parameters.AddWithValue("@m", memberId);
            int openLoans = Convert.ToInt32(loanCmd.ExecuteScalar());
            if (openLoans > 0)
                throw new Exception($"Không thể {actionLabel}: độc giả vẫn còn {openLoans} cuốn sách đang mượn chưa trả.");
        }

        using (var holdCmd = new SqlCommand("""
            IF OBJECT_ID('dbo.LoanHolds', 'U') IS NOT NULL
                SELECT COUNT(*) FROM dbo.LoanHolds WHERE MemberId = @m AND HoldStatus = 'Waiting'
            ELSE SELECT 0;
            """, c))
        {
            holdCmd.Parameters.AddWithValue("@m", memberId);
            int openHolds = Convert.ToInt32(holdCmd.ExecuteScalar());
            if (openHolds > 0)
                throw new Exception($"Không thể {actionLabel}: độc giả đang có {openHolds} lượt giữ / đặt trước trong Hàng chờ.");
        }

        using (var fineCmd = new SqlCommand("""
            IF OBJECT_ID('dbo.Fines', 'U') IS NOT NULL
                SELECT COALESCE(SUM(Amount), 0) FROM dbo.Fines WHERE MemberId = @m AND FineStatus = 'Unpaid'
            ELSE SELECT 0;
            """, c))
        {
            fineCmd.Parameters.AddWithValue("@m", memberId);
            decimal unpaid = Convert.ToDecimal(fineCmd.ExecuteScalar());
            if (unpaid > 0)
                throw new Exception($"Không thể {actionLabel}: độc giả còn nợ tiền phạt {unpaid:N0} VNĐ chưa thanh toán.");
        }
    }
}
