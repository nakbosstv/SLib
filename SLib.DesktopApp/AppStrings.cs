namespace SLib.DesktopApp;

internal static class AppStrings
{
    public static bool IsEnglish => AppSettings.Current.Language == "en";

    public static string T(string vi, string en) => IsEnglish ? en : vi;

    public static string ScreenTitle(string viKey) => IsEnglish ? viKey switch
    {
        "Sách" => "Books",
        "Độc giả" => "Members",
        "Phiếu mượn" => "Loans",
        "Bản sách" => "Book Copies",
        "Tác giả của sách" => "Book Authors",
        "Thể loại của sách" => "Book Categories",
        "Chi tiết mượn trả" => "Loan Items",
        "Nhà xuất bản" => "Publishers",
        "Tác giả" => "Authors",
        "Thể loại sách" => "Categories",
        "Ngôn ngữ" => "Languages",
        "Nơi lưu trữ sách" => "Locations",
        "Phân loại độc giả" => "Member Types",
        _ => viKey
    } : viKey;

    public static string ColumnLabel(string table, string col)
    {
        if (col == "MemberTypeId")
            return IsEnglish ? (table == "MemberTypes" ? "Type ID" : "Member Type")
                             : (table == "MemberTypes" ? "Mã loại độc giả" : "Loại độc giả");

        if (IsEnglish)
        {
            return col switch
            {
                "BookId" => "Book ID",
                "ISBN" => "ISBN",
                "Title" => "Title",
                "Subtitle" => "Subtitle",
                "PublisherId" => "Publisher ID",
                "LanguageId" => "Language ID",
                "PublicationYear" => "Year",
                "Edition" => "Edition",
                "Description" => "Description",
                "PageCount" => "Pages",
                "CoverImagePath" => "Cover Path",
                "IsActive" => "Active",
                "CreatedAt" => "Created",
                "UpdatedAt" => "Updated",
                "PublisherName" => "Publisher Name",
                "Address" => "Address",
                "Phone" => "Phone",
                "Email" => "Email",
                "Website" => "Website",
                "AuthorId" => "Author ID",
                "AuthorName" => "Author Name",
                "Biography" => "Biography",
                "BirthDate" => "Birth Date",
                "DeathDate" => "Death Date",
                "CategoryId" => "Category ID",
                "CategoryName" => "Category Name",
                "ParentCategoryId" => "Parent Category",
                "LanguageCode" => "Lang Code",
                "LanguageName" => "Language",
                "LocationId" => "Location ID",
                "LocationCode" => "Location Code",
                "LocationName" => "Location Name",
                "Floor" => "Floor",
                "Room" => "Room",
                "Shelf" => "Shelf",
                "BookCopyId" => "Copy ID",
                "Barcode" => "Barcode",
                "AcquisitionDate" => "Acquired",
                "AcquisitionPrice" => "Price",
                "CopyCondition" => "Condition",
                "CopyStatus" => "Status",
                "Notes" => "Notes",
                "TypeName" => "Member Type",
                "MaxActiveLoans" => "Max Loans",
                "LoanPeriodDays" => "Loan Days",
                "MaxRenewals" => "Max Renewals",
                "MemberId" => "Member ID",
                "MemberCode" => "Card Code",
                "FullName" => "Full Name",
                "DateOfBirth" => "Birth Date",
                "Gender" => "Gender",
                "Organization" => "Organization",
                "RegisteredAt" => "Registered",
                "ExpiredAt" => "Expires",
                "MemberStatus" => "Card Status",
                "LoanId" => "Loan ID",
                "LoanCode" => "Loan Code",
                "EmployeeId" => "Staff",
                "BorrowedAt" => "Borrowed",
                "LoanStatus" => "Loan Status",
                "LoanItemId" => "Item ID",
                "DueAt" => "Due Date",
                "ReturnedAt" => "Returned",
                "ItemStatus" => "Item Status",
                "ReturnCondition" => "Return Cond.",
                "RenewalCount" => "Renewals",
                "AuthorOrder" => "Order",
                "Contribution" => "Role",
                "DisplayBookTitle" => "Book Title",
                "DisplayAuthorName" => "Author",
                "DisplayCategoryName" => "Category",
                "DisplayParentCategory" => "Parent Category",
                "DisplayPublisherName" => "Publisher",
                "DisplayLanguageName" => "Language",
                "DisplayLocation" => "Shelf Location",
                "DisplayMemberType" => "Member Type",
                "DisplayLoanCode" => "Loan Code",
                "DisplayMemberName" => "Member",
                "DisplayBarcode" => "Barcode",
                _ => col
            };
        }

        return col switch
        {
            "PublisherName" => "Nhà xuất bản",
            "Address" => "Địa chỉ",
            "Phone" => "Điện thoại",
            "Email" => "Email",
            "Website" => "Website",
            "IsActive" => "Hoạt động",
            "CreatedAt" => "Ngày tạo",
            "AuthorName" => "Tên tác giả",
            "Biography" => "Tiểu sử",
            "BirthDate" => "Ngày sinh",
            "DeathDate" => "Ngày mất",
            "CategoryName" => "Tên thể loại",
            "Description" => "Mô tả",
            "LanguageCode" => "Mã ngôn ngữ",
            "LanguageName" => "Ngôn ngữ",
            "Title" => "Tên sách",
            "Subtitle" => "Phụ đề",
            "PublicationYear" => "Năm xuất bản",
            "Edition" => "Lần xuất bản",
            "PageCount" => "Số trang",
            "CoverImagePath" => "Ảnh bìa",
            "UpdatedAt" => "Cập nhật",
            "LocationCode" => "Mã vị trí",
            "LocationName" => "Tên vị trí",
            "Floor" => "Tầng",
            "Room" => "Phòng",
            "Shelf" => "Kệ",
            "Barcode" => "Mã vạch",
            "AcquisitionDate" => "Ngày nhập",
            "AcquisitionPrice" => "Giá nhập",
            "CopyCondition" => "Tình trạng",
            "CopyStatus" => "Trạng thái bản sách",
            "Notes" => "Ghi chú",
            "TypeName" => "Loại độc giả",
            "MaxActiveLoans" => "Số bản mượn tối đa",
            "LoanPeriodDays" => "Số ngày mượn",
            "MaxRenewals" => "Số lần gia hạn tối đa",
            "MemberCode" => "Mã thẻ",
            "FullName" => "Họ tên",
            "DateOfBirth" => "Ngày sinh",
            "Gender" => "Giới tính",
            "Organization" => "Đơn vị",
            "RegisteredAt" => "Ngày đăng ký",
            "ExpiredAt" => "Ngày hết hạn",
            "MemberStatus" => "Trạng thái thẻ",
            "LoanCode" => "Mã phiếu",
            "BorrowedAt" => "Ngày mượn",
            "LoanStatus" => "Trạng thái phiếu",
            "DueAt" => "Hạn trả",
            "ReturnedAt" => "Ngày trả",
            "ItemStatus" => "Trạng thái mượn",
            "ReturnCondition" => "Tình trạng khi trả",
            "RenewalCount" => "Số lần gia hạn",
            "AuthorOrder" => "Thứ tự tác giả",
            "Contribution" => "Vai trò",
            "BookId" => "Mã sách",
            "PublisherId" => "Mã NXB",
            "LanguageId" => "Mã ngôn ngữ",
            "AuthorId" => "Mã tác giả",
            "CategoryId" => "Mã thể loại",
            "ParentCategoryId" => "Thể loại cha",
            "LocationId" => "Mã vị trí",
            "BookCopyId" => "Mã bản sách",
            "MemberId" => "Mã độc giả",
            "LoanId" => "ID phiếu",
            "LoanItemId" => "Mã dòng mượn",
            "EmployeeId" => "Nhân viên",
            "DisplayBookTitle" => "Tên sách",
            "DisplayAuthorName" => "Tên tác giả",
            "DisplayCategoryName" => "Tên thể loại",
            "DisplayParentCategory" => "Thể loại cha",
            "DisplayPublisherName" => "Nhà xuất bản",
            "DisplayLanguageName" => "Ngôn ngữ",
            "DisplayLocation" => "Vị trí kệ",
            "DisplayMemberType" => "Loại độc giả",
            "DisplayLoanCode" => "Mã phiếu",
            "DisplayMemberName" => "Độc giả",
            "DisplayBarcode" => "Mã vạch",
            _ => col.EndsWith("Id") ? "Mã " + col[..^2] : col
        };
    }

    public static string TableSubtitle(string table, bool readOnly)
    {
        if (readOnly)
            return T("Chế độ chỉ đọc — hỗ trợ tìm kiếm nhanh và xuất dữ liệu CSV",
                     "Read-only mode — instant search and CSV export supported");
        return table switch
        {
            "Books" => T("Biên mục đầu sách, mã ISBN, nhà xuất bản, ngôn ngữ và trạng thái lưu hành", "Catalog books, ISBN, publishers, languages and circulation status"),
            "BookCopies" => T("Theo dõi từng bản sách vật lý theo mã vạch, kệ lưu trữ và tình trạng", "Track physical book copies by barcode, shelf location and condition"),
            "Members" => T("Quản lý hồ sơ thẻ độc giả, hạn thẻ và phân loại chính sách mượn", "Manage library member cards, expiration dates and borrowing policies"),
            "MemberTypes" => T("Thiết lập hạn mức mượn tối đa, thời hạn mượn và số lần gia hạn", "Configure max active loans, loan periods and renewal allowances"),
            "Loans" => T("Lập phiếu mượn mới và theo dõi trạng thái phiếu đang lưu hành", "Create loans and monitor active circulation records"),
            "LoanItems" => T("Ghi nhận nhận trả sách, đánh giá tình trạng vật lý và lưu lịch sử", "Track individual borrowed items, returns and physical condition"),
            "Publishers" => T("Danh mục nhà xuất bản liên kết với đầu sách", "Manage publishers linked to catalog books"),
            "Authors" => T("Danh mục tác giả kèm tiểu sử và mốc thời gian", "Manage authors, biographies and dates"),
            "Categories" => T("Phân loại chủ đề sách theo cấu trúc cha – con", "Organize book subjects in a parent–child hierarchy"),
            "Languages" => T("Danh mục ngôn ngữ xuất bản của tài liệu", "Manage publication languages"),
            "Locations" => T("Vị trí tầng, phòng và kệ lưu trữ bản sách trong kho", "Configure floors, rooms and shelves in library storage"),
            "BookAuthors" => T("Liên kết giữa đầu sách và tác giả theo thứ tự đóng góp", "Link books with authors and contribution roles"),
            "BookCategories" => T("Liên kết phân loại thể loại cho từng đầu sách", "Assign subject categories to books"),
            _ => T("Quản lý và cập nhật dữ liệu trực tiếp trên SQL Server", "Manage and update records directly on SQL Server")
        };
    }

    public static string KpiLabel(string viMetric) => IsEnglish ? viMetric switch
    {
        "Đầu sách" => "Titles",
        "Bản sách" => "Copies",
        "Sẵn sàng" => "Available",
        "Độc giả" => "Members",
        "Đang mượn" => "On Loan",
        "Đang chờ" => "On Hold",
        "Quá hạn" => "Overdue",
        "Nợ phạt" => "Unpaid Fines",
        "Đã trả" => "Returned",
        _ => viMetric
    } : viMetric;

    public static string EnumLabel(string columnName, string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        if (IsEnglish)
        {
            return (columnName, raw) switch
            {
                ("CopyStatus", "OnLoan") => "On Loan",
                ("FineStatus", "Unpaid") => "Unpaid",
                ("FineStatus", "Paid") => "Paid",
                ("FineStatus", "Waived") => "Waived",
                _ => raw
            };
        }

        return (columnName, raw) switch
        {
            ("Gender", "Male") => "Nam",
            ("Gender", "Female") => "Nữ",
            ("Gender", "Other") => "Khác",

            ("MemberStatus", "Active") => "Đang hoạt động",
            ("MemberStatus", "Suspended") => "Tạm khóa",
            ("MemberStatus", "Expired") => "Hết hạn",
            ("MemberStatus", "Closed") => "Đã đóng",

            ("CopyCondition", "New") or ("ReturnCondition", "New") => "Mới",
            ("CopyCondition", "Good") or ("ReturnCondition", "Good") => "Tốt",
            ("CopyCondition", "Fair") or ("ReturnCondition", "Fair") => "Trung bình",
            ("CopyCondition", "Damaged") or ("ReturnCondition", "Damaged") => "Hư hỏng",

            ("CopyStatus", "Available") => "Sẵn sàng",
            ("CopyStatus", "OnLoan") => "Đang mượn",
            ("CopyStatus", "Reserved") => "Đang tạm giữ",
            ("CopyStatus", "Lost") => "Báo mất",
            ("CopyStatus", "Withdrawn") => "Đã loại",

            ("LoanStatus", "Active") => "Đang mở",
            ("LoanStatus", "Completed") => "Hoàn tất",
            ("LoanStatus", "Cancelled") => "Đã hủy",

            ("ItemStatus", "Borrowed") => "Đang mượn",
            ("ItemStatus", "Returned") => "Đã trả",
            ("ItemStatus", "Lost") => "Báo mất",

            ("HoldStatus", "Waiting") => "Đang chờ",
            ("HoldStatus", "Approved") => "Đã duyệt",
            ("HoldStatus", "Cancelled") => "Đã hủy",
            ("HoldStatus", "Expired") => "Hết hạn giữ",

            ("FineStatus", "Unpaid") => "Chưa thanh toán",
            ("FineStatus", "Paid") => "Đã thu",
            ("FineStatus", "Waived") => "Đã miễn giảm",

            ("FineType", "Overdue") => "Trả quá hạn",
            ("FineType", "Damaged") => "Làm hư hỏng",
            ("FineType", "Lost") => "Làm mất sách",
            ("FineType", "Other") => "Phạt khác",

            _ => raw
        };
    }
}
