using System.Data;

namespace SLib.DesktopApp;

public sealed partial class SqlLibrary
{
    public DataTable ListForDisplay(string table)
    {
        CheckTable(table);
        if (IsReader) return ReaderList(table);

        return table switch
        {
            "BookAuthors" => Query("""
                SELECT
                    ba.BookId,
                    b.Title AS DisplayBookTitle,
                    ba.AuthorId,
                    a.AuthorName AS DisplayAuthorName,
                    ba.AuthorOrder,
                    ba.Contribution
                FROM dbo.BookAuthors ba
                LEFT JOIN dbo.Books b ON b.BookId = ba.BookId
                LEFT JOIN dbo.Authors a ON a.AuthorId = ba.AuthorId
                ORDER BY b.Title, ba.AuthorOrder;
                """),

            "BookCategories" => Query("""
                SELECT
                    bc.BookId,
                    b.Title AS DisplayBookTitle,
                    bc.CategoryId,
                    c.CategoryName AS DisplayCategoryName
                FROM dbo.BookCategories bc
                LEFT JOIN dbo.Books b ON b.BookId = bc.BookId
                LEFT JOIN dbo.Categories c ON c.CategoryId = bc.CategoryId
                ORDER BY b.Title, c.CategoryName;
                """),

            "BookCopies" => Query("""
                SELECT
                    c.BookCopyId,
                    c.BookId,
                    b.Title AS DisplayBookTitle,
                    c.Barcode,
                    c.LocationId,
                    CASE
                        WHEN l.LocationId IS NULL THEN N'Chưa gán vị trí'
                        ELSE CONCAT_WS(N' · ',
                            CASE WHEN NULLIF(LTRIM(RTRIM(l.Floor)), N'') IS NOT NULL THEN N'Tầng ' + l.Floor END,
                            CASE WHEN NULLIF(LTRIM(RTRIM(l.Room)), N'') IS NOT NULL THEN N'Phòng ' + l.Room END,
                            CASE WHEN NULLIF(LTRIM(RTRIM(l.Shelf)), N'') IS NOT NULL THEN N'Kệ ' + l.Shelf END,
                            NULLIF(LTRIM(RTRIM(l.LocationName)), N'')
                        )
                    END AS DisplayLocation,
                    c.AcquisitionDate,
                    c.AcquisitionPrice,
                    c.CopyCondition,
                    c.CopyStatus,
                    c.Notes
                FROM dbo.BookCopies c
                LEFT JOIN dbo.Books b ON b.BookId = c.BookId
                LEFT JOIN dbo.Locations l ON l.LocationId = c.LocationId
                ORDER BY c.BookCopyId DESC;
                """),

            "Books" => Query("""
                SELECT
                    b.BookId,
                    b.ISBN,
                    b.Title,
                    b.Subtitle,
                    b.PublisherId,
                    COALESCE(p.PublisherName, N'') AS DisplayPublisherName,
                    b.LanguageId,
                    COALESCE(lang.LanguageName, N'') AS DisplayLanguageName,
                    b.PublicationYear,
                    b.Edition,
                    b.Description,
                    b.PageCount,
                    b.CoverImagePath,
                    b.IsActive,
                    b.CreatedAt,
                    b.UpdatedAt
                FROM dbo.Books b
                LEFT JOIN dbo.Publishers p ON p.PublisherId = b.PublisherId
                LEFT JOIN dbo.Languages lang ON lang.LanguageId = b.LanguageId
                ORDER BY b.BookId;
                """),

            "Members" => Query("""
                SELECT
                    m.MemberId,
                    m.MemberCode,
                    m.MemberTypeId,
                    mt.TypeName AS DisplayMemberType,
                    m.FullName,
                    m.DateOfBirth,
                    m.Gender,
                    m.Email,
                    m.Phone,
                    m.Address,
                    m.Organization,
                    m.RegisteredAt,
                    m.ExpiredAt,
                    m.MemberStatus,
                    m.Notes
                FROM dbo.Members m
                LEFT JOIN dbo.MemberTypes mt ON mt.MemberTypeId = m.MemberTypeId
                ORDER BY m.MemberId;
                """),

            "Categories" => Query("""
                SELECT
                    c.CategoryId,
                    c.CategoryName,
                    c.ParentCategoryId,
                    COALESCE(p.CategoryName, N'—') AS DisplayParentCategory,
                    c.Description,
                    c.IsActive
                FROM dbo.Categories c
                LEFT JOIN dbo.Categories p ON p.CategoryId = c.ParentCategoryId
                ORDER BY COALESCE(p.CategoryName, c.CategoryName), c.CategoryName;
                """),

            "LoanItems" => Query("""
                SELECT
                    i.LoanItemId,
                    i.LoanId,
                    l.LoanCode AS DisplayLoanCode,
                    m.FullName AS DisplayMemberName,
                    i.BookCopyId,
                    b.Title AS DisplayBookTitle,
                    c.Barcode AS DisplayBarcode,
                    i.DueAt,
                    i.ReturnedAt,
                    i.ItemStatus,
                    i.ReturnCondition,
                    i.Notes
                FROM dbo.LoanItems i
                LEFT JOIN dbo.Loans l ON l.LoanId = i.LoanId
                LEFT JOIN dbo.Members m ON m.MemberId = l.MemberId
                LEFT JOIN dbo.BookCopies c ON c.BookCopyId = i.BookCopyId
                LEFT JOIN dbo.Books b ON b.BookId = c.BookId
                ORDER BY i.LoanItemId DESC;
                """),

            _ => List(table)
        };
    }
}
