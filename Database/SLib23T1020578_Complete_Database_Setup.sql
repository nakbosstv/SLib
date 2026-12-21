SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF DB_ID(N'LibraryManagementDB') IS NULL
BEGIN
    CREATE DATABASE LibraryManagementDB;
END;
GO

USE LibraryManagementDB;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.Publishers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Publishers
    (
        PublisherId     INT IDENTITY(1,1) NOT NULL,
        PublisherName   NVARCHAR(200) NOT NULL,
        Address         NVARCHAR(300) NULL,
        Phone           VARCHAR(20) NULL,
        Email           VARCHAR(254) NULL,
        Website         VARCHAR(300) NULL,
        IsActive        BIT NOT NULL
            CONSTRAINT DF_Publishers_IsActive DEFAULT (1),
        CreatedAt       DATETIME2(0) NOT NULL
            CONSTRAINT DF_Publishers_CreatedAt DEFAULT (SYSDATETIME()),

        CONSTRAINT PK_Publishers
            PRIMARY KEY (PublisherId)
    );
END;
GO

IF OBJECT_ID(N'dbo.Authors', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Authors
    (
        AuthorId        INT IDENTITY(1,1) NOT NULL,
        AuthorName      NVARCHAR(200) NOT NULL,
        Biography       NVARCHAR(MAX) NULL,
        BirthDate       DATE NULL,
        DeathDate       DATE NULL,
        IsActive        BIT NOT NULL
            CONSTRAINT DF_Authors_IsActive DEFAULT (1),

        CONSTRAINT PK_Authors
            PRIMARY KEY (AuthorId),

        CONSTRAINT CK_Authors_Dates
            CHECK (DeathDate IS NULL OR BirthDate IS NULL OR DeathDate >= BirthDate)
    );
END;
GO

IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Categories
    (
        CategoryId          INT IDENTITY(1,1) NOT NULL,
        CategoryName        NVARCHAR(150) NOT NULL,
        ParentCategoryId    INT NULL,
        Description         NVARCHAR(500) NULL,
        IsActive            BIT NOT NULL
            CONSTRAINT DF_Categories_IsActive DEFAULT (1),

        CONSTRAINT PK_Categories
            PRIMARY KEY (CategoryId),

        CONSTRAINT FK_Categories_Parent
            FOREIGN KEY (ParentCategoryId)
            REFERENCES dbo.Categories(CategoryId),

        CONSTRAINT CK_Categories_NotOwnParent
            CHECK (ParentCategoryId IS NULL OR ParentCategoryId <> CategoryId)
    );
END;
GO

IF OBJECT_ID(N'dbo.Languages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Languages
    (
        LanguageId      INT IDENTITY(1,1) NOT NULL,
        LanguageCode    VARCHAR(10) NOT NULL,
        LanguageName    NVARCHAR(100) NOT NULL,
        IsActive        BIT NOT NULL
            CONSTRAINT DF_Languages_IsActive DEFAULT (1),

        CONSTRAINT PK_Languages
            PRIMARY KEY (LanguageId),

        CONSTRAINT UQ_Languages_Code
            UNIQUE (LanguageCode)
    );
END;
GO

IF OBJECT_ID(N'dbo.Books', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Books
    (
        BookId              INT IDENTITY(1,1) NOT NULL,
        ISBN                VARCHAR(20) NULL,
        Title               NVARCHAR(300) NOT NULL,
        Subtitle            NVARCHAR(300) NULL,
        PublisherId         INT NULL,
        LanguageId          INT NULL,
        PublicationYear     SMALLINT NULL,
        Edition             NVARCHAR(50) NULL,
        Description         NVARCHAR(MAX) NULL,
        PageCount           INT NULL,
        CoverImagePath      NVARCHAR(500) NULL,
        IsActive            BIT NOT NULL
            CONSTRAINT DF_Books_IsActive DEFAULT (1),
        CreatedAt           DATETIME2(0) NOT NULL
            CONSTRAINT DF_Books_CreatedAt DEFAULT (SYSDATETIME()),
        UpdatedAt           DATETIME2(0) NULL,

        CONSTRAINT PK_Books
            PRIMARY KEY (BookId),

        CONSTRAINT FK_Books_Publishers
            FOREIGN KEY (PublisherId)
            REFERENCES dbo.Publishers(PublisherId),

        CONSTRAINT FK_Books_Languages
            FOREIGN KEY (LanguageId)
            REFERENCES dbo.Languages(LanguageId),

        CONSTRAINT CK_Books_PublicationYear
            CHECK (PublicationYear IS NULL OR PublicationYear BETWEEN 1000 AND 9999),

        CONSTRAINT CK_Books_PageCount
            CHECK (PageCount IS NULL OR PageCount > 0)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Books_ISBN' AND object_id = OBJECT_ID(N'dbo.Books'))
    CREATE UNIQUE INDEX UX_Books_ISBN
    ON dbo.Books(ISBN)
    WHERE ISBN IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Books_Title' AND object_id = OBJECT_ID(N'dbo.Books'))
    CREATE INDEX IX_Books_Title
    ON dbo.Books(Title);
GO

IF OBJECT_ID(N'dbo.BookAuthors', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookAuthors
    (
        BookId          INT NOT NULL,
        AuthorId        INT NOT NULL,
        AuthorOrder     SMALLINT NOT NULL
            CONSTRAINT DF_BookAuthors_AuthorOrder DEFAULT (1),
        Contribution    NVARCHAR(100) NULL,

        CONSTRAINT PK_BookAuthors
            PRIMARY KEY (BookId, AuthorId),

        CONSTRAINT FK_BookAuthors_Books
            FOREIGN KEY (BookId)
            REFERENCES dbo.Books(BookId),

        CONSTRAINT FK_BookAuthors_Authors
            FOREIGN KEY (AuthorId)
            REFERENCES dbo.Authors(AuthorId),

        CONSTRAINT CK_BookAuthors_Order
            CHECK (AuthorOrder > 0)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookAuthors_AuthorId' AND object_id = OBJECT_ID(N'dbo.BookAuthors'))
    CREATE INDEX IX_BookAuthors_AuthorId
    ON dbo.BookAuthors(AuthorId);
GO

IF OBJECT_ID(N'dbo.BookCategories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookCategories
    (
        BookId      INT NOT NULL,
        CategoryId  INT NOT NULL,

        CONSTRAINT PK_BookCategories
            PRIMARY KEY (BookId, CategoryId),

        CONSTRAINT FK_BookCategories_Books
            FOREIGN KEY (BookId)
            REFERENCES dbo.Books(BookId),

        CONSTRAINT FK_BookCategories_Categories
            FOREIGN KEY (CategoryId)
            REFERENCES dbo.Categories(CategoryId)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookCategories_CategoryId' AND object_id = OBJECT_ID(N'dbo.BookCategories'))
    CREATE INDEX IX_BookCategories_CategoryId
    ON dbo.BookCategories(CategoryId);
GO

IF OBJECT_ID(N'dbo.Locations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Locations
    (
        LocationId      INT IDENTITY(1,1) NOT NULL,
        LocationCode    VARCHAR(30) NOT NULL,
        LocationName    NVARCHAR(150) NOT NULL,
        Floor           NVARCHAR(30) NULL,
        Room            NVARCHAR(50) NULL,
        Shelf           NVARCHAR(50) NULL,
        Description     NVARCHAR(300) NULL,
        IsActive        BIT NOT NULL
            CONSTRAINT DF_Locations_IsActive DEFAULT (1),

        CONSTRAINT PK_Locations
            PRIMARY KEY (LocationId),

        CONSTRAINT UQ_Locations_Code
            UNIQUE (LocationCode)
    );
END;
GO

IF OBJECT_ID(N'dbo.BookCopies', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookCopies
    (
        BookCopyId          INT IDENTITY(1,1) NOT NULL,
        BookId              INT NOT NULL,
        Barcode             VARCHAR(50) NOT NULL,
        LocationId          INT NULL,
        AcquisitionDate     DATE NULL,
        AcquisitionPrice    DECIMAL(18,2) NULL,
        CopyCondition       VARCHAR(20) NOT NULL
            CONSTRAINT DF_BookCopies_Condition DEFAULT ('Good'),
        CopyStatus          VARCHAR(20) NOT NULL
            CONSTRAINT DF_BookCopies_Status DEFAULT ('Available'),
        Notes               NVARCHAR(500) NULL,

        CONSTRAINT PK_BookCopies
            PRIMARY KEY (BookCopyId),

        CONSTRAINT UQ_BookCopies_Barcode
            UNIQUE (Barcode),

        CONSTRAINT FK_BookCopies_Books
            FOREIGN KEY (BookId)
            REFERENCES dbo.Books(BookId),

        CONSTRAINT FK_BookCopies_Locations
            FOREIGN KEY (LocationId)
            REFERENCES dbo.Locations(LocationId),

        CONSTRAINT CK_BookCopies_Condition
            CHECK (CopyCondition IN ('New', 'Good', 'Fair', 'Damaged')),

        CONSTRAINT CK_BookCopies_Status
            CHECK (CopyStatus IN ('Available', 'OnLoan', 'Reserved', 'Lost', 'Withdrawn')),

        CONSTRAINT CK_BookCopies_AcquisitionPrice
            CHECK (AcquisitionPrice IS NULL OR AcquisitionPrice >= 0)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookCopies_BookId_Status' AND object_id = OBJECT_ID(N'dbo.BookCopies'))
    CREATE INDEX IX_BookCopies_BookId_Status
    ON dbo.BookCopies(BookId, CopyStatus);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookCopies_LocationId' AND object_id = OBJECT_ID(N'dbo.BookCopies'))
    CREATE INDEX IX_BookCopies_LocationId
    ON dbo.BookCopies(LocationId);
GO

IF OBJECT_ID(N'dbo.MemberTypes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MemberTypes
    (
        MemberTypeId       INT IDENTITY(1,1) NOT NULL,
        TypeName           NVARCHAR(100) NOT NULL,
        MaxActiveLoans     INT NOT NULL
            CONSTRAINT DF_MemberTypes_MaxLoans DEFAULT (3),
        LoanPeriodDays     INT NOT NULL
            CONSTRAINT DF_MemberTypes_LoanDays DEFAULT (14),
        MaxRenewals        INT NOT NULL
            CONSTRAINT DF_MemberTypes_MaxRenewals DEFAULT (0),
        IsActive           BIT NOT NULL
            CONSTRAINT DF_MemberTypes_IsActive DEFAULT (1),

        CONSTRAINT PK_MemberTypes
            PRIMARY KEY (MemberTypeId),

        CONSTRAINT UQ_MemberTypes_TypeName
            UNIQUE (TypeName),

        CONSTRAINT CK_MemberTypes_MaxLoans
            CHECK (MaxActiveLoans >= 0),

        CONSTRAINT CK_MemberTypes_LoanDays
            CHECK (LoanPeriodDays > 0),

        CONSTRAINT CK_MemberTypes_MaxRenewals
            CHECK (MaxRenewals >= 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.Members', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Members
    (
        MemberId        INT IDENTITY(1,1) NOT NULL,
        MemberCode      VARCHAR(30) NOT NULL,
        MemberTypeId    INT NOT NULL,
        FullName        NVARCHAR(200) NOT NULL,
        DateOfBirth     DATE NULL,
        Gender          VARCHAR(20) NULL,
        Email           VARCHAR(254) NULL,
        Phone           VARCHAR(20) NULL,
        Address         NVARCHAR(300) NULL,
        Organization    NVARCHAR(200) NULL,
        RegisteredAt    DATETIME2(0) NOT NULL
            CONSTRAINT DF_Members_RegisteredAt DEFAULT (SYSDATETIME()),
        ExpiredAt       DATE NULL,
        MemberStatus    VARCHAR(20) NOT NULL
            CONSTRAINT DF_Members_Status DEFAULT ('Active'),
        Notes           NVARCHAR(500) NULL,

        CONSTRAINT PK_Members
            PRIMARY KEY (MemberId),

        CONSTRAINT UQ_Members_MemberCode
            UNIQUE (MemberCode),

        CONSTRAINT FK_Members_MemberTypes
            FOREIGN KEY (MemberTypeId)
            REFERENCES dbo.MemberTypes(MemberTypeId),

        CONSTRAINT CK_Members_Gender
            CHECK (Gender IS NULL OR Gender IN ('Male', 'Female', 'Other')),

        CONSTRAINT CK_Members_Status
            CHECK (MemberStatus IN ('Active', 'Suspended', 'Expired', 'Closed')),

        CONSTRAINT CK_Members_ExpiredAt
            CHECK (ExpiredAt IS NULL OR ExpiredAt >= CONVERT(DATE, RegisteredAt))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Members_FullName' AND object_id = OBJECT_ID(N'dbo.Members'))
    CREATE INDEX IX_Members_FullName
    ON dbo.Members(FullName);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Members_MemberTypeId' AND object_id = OBJECT_ID(N'dbo.Members'))
    CREATE INDEX IX_Members_MemberTypeId
    ON dbo.Members(MemberTypeId);
GO

IF OBJECT_ID(N'dbo.Loans', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Loans
    (
        LoanId          INT IDENTITY(1,1) NOT NULL,
        LoanCode        VARCHAR(30) NOT NULL,
        MemberId        INT NOT NULL,
        EmployeeId      INT NULL,
        BorrowedAt      DATETIME2(0) NOT NULL
            CONSTRAINT DF_Loans_BorrowedAt DEFAULT (SYSDATETIME()),
        LoanStatus      VARCHAR(20) NOT NULL
            CONSTRAINT DF_Loans_Status DEFAULT ('Active'),
        Notes           NVARCHAR(500) NULL,

        CONSTRAINT PK_Loans
            PRIMARY KEY (LoanId),

        CONSTRAINT UQ_Loans_LoanCode
            UNIQUE (LoanCode),

        CONSTRAINT FK_Loans_Members
            FOREIGN KEY (MemberId)
            REFERENCES dbo.Members(MemberId),

        CONSTRAINT CK_Loans_Status
            CHECK (LoanStatus IN ('Active', 'Completed', 'Cancelled'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Loans_MemberId_BorrowedAt' AND object_id = OBJECT_ID(N'dbo.Loans'))
    CREATE INDEX IX_Loans_MemberId_BorrowedAt
    ON dbo.Loans(MemberId, BorrowedAt DESC);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Loans_Status' AND object_id = OBJECT_ID(N'dbo.Loans'))
    CREATE INDEX IX_Loans_Status
    ON dbo.Loans(LoanStatus);
GO

IF OBJECT_ID(N'dbo.LoanItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LoanItems
    (
        LoanItemId      INT IDENTITY(1,1) NOT NULL,
        LoanId          INT NOT NULL,
        BookCopyId      INT NOT NULL,
        DueAt           DATETIME2(0) NOT NULL,
        ReturnedAt      DATETIME2(0) NULL,
        ItemStatus      VARCHAR(20) NOT NULL
            CONSTRAINT DF_LoanItems_Status DEFAULT ('Borrowed'),
        ReturnCondition VARCHAR(20) NULL,
        RenewalCount    INT NOT NULL
            CONSTRAINT DF_LoanItems_RenewalCount DEFAULT (0),
        Notes           NVARCHAR(500) NULL,

        CONSTRAINT PK_LoanItems
            PRIMARY KEY (LoanItemId),

        CONSTRAINT FK_LoanItems_Loans
            FOREIGN KEY (LoanId)
            REFERENCES dbo.Loans(LoanId),

        CONSTRAINT FK_LoanItems_BookCopies
            FOREIGN KEY (BookCopyId)
            REFERENCES dbo.BookCopies(BookCopyId),

        CONSTRAINT CK_LoanItems_Status
            CHECK (ItemStatus IN ('Borrowed', 'Returned', 'Lost')),

        CONSTRAINT CK_LoanItems_ReturnedAt
            CHECK (
                (ItemStatus = 'Borrowed' AND ReturnedAt IS NULL)
                OR
                (ItemStatus IN ('Returned', 'Lost') AND ReturnedAt IS NOT NULL)
            ),

        CONSTRAINT CK_LoanItems_ReturnCondition
            CHECK (ReturnCondition IS NULL OR ReturnCondition IN ('New', 'Good', 'Fair', 'Damaged')),

        CONSTRAINT CK_LoanItems_RenewalCount
            CHECK (RenewalCount >= 0)
    );
END;
GO

IF COL_LENGTH(N'dbo.LoanItems', N'RenewalCount') IS NULL
BEGIN
    ALTER TABLE dbo.LoanItems
        ADD RenewalCount INT NOT NULL
        CONSTRAINT DF_LoanItems_RenewalCount DEFAULT (0);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LoanItems_ActiveCopy' AND object_id = OBJECT_ID(N'dbo.LoanItems'))
    CREATE UNIQUE INDEX UX_LoanItems_ActiveCopy
    ON dbo.LoanItems(BookCopyId)
    WHERE ReturnedAt IS NULL
      AND ItemStatus = 'Borrowed';
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LoanItems_LoanId' AND object_id = OBJECT_ID(N'dbo.LoanItems'))
    CREATE INDEX IX_LoanItems_LoanId
    ON dbo.LoanItems(LoanId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LoanItems_DueAt' AND object_id = OBJECT_ID(N'dbo.LoanItems'))
    CREATE INDEX IX_LoanItems_DueAt
    ON dbo.LoanItems(DueAt)
    WHERE ReturnedAt IS NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LoanItems_BookCopyId' AND object_id = OBJECT_ID(N'dbo.LoanItems'))
    CREATE INDEX IX_LoanItems_BookCopyId
    ON dbo.LoanItems(BookCopyId);
GO

IF OBJECT_ID(N'dbo.LoanHolds', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LoanHolds
    (
        HoldId          INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_LoanHolds PRIMARY KEY,
        HoldCode        VARCHAR(30) NOT NULL
            CONSTRAINT UQ_LoanHolds_Code UNIQUE,
        MemberId        INT NOT NULL
            CONSTRAINT FK_LoanHolds_Members REFERENCES dbo.Members(MemberId),
        BookId          INT NOT NULL
            CONSTRAINT FK_LoanHolds_Books REFERENCES dbo.Books(BookId),
        BookCopyId      INT NULL
            CONSTRAINT FK_LoanHolds_BookCopies REFERENCES dbo.BookCopies(BookCopyId),
        HoldType        VARCHAR(20) NOT NULL
            CONSTRAINT CK_LoanHolds_Type CHECK (HoldType IN ('Pickup', 'Waitlist')),
        HoldStatus      VARCHAR(20) NOT NULL
            CONSTRAINT DF_LoanHolds_Status DEFAULT ('Waiting')
            CONSTRAINT CK_LoanHolds_Status CHECK (HoldStatus IN ('Waiting', 'Approved', 'Cancelled', 'Expired')),
        CreatedAt       DATETIME2(0) NOT NULL
            CONSTRAINT DF_LoanHolds_CreatedAt DEFAULT (SYSDATETIME()),
        ExpiresAt       DATETIME2(0) NOT NULL,
        Notes           NVARCHAR(500) NULL
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LoanHolds_Active' AND object_id = OBJECT_ID(N'dbo.LoanHolds'))
    CREATE INDEX IX_LoanHolds_Active ON dbo.LoanHolds(HoldStatus, HoldType, ExpiresAt);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LoanHolds_Member' AND object_id = OBJECT_ID(N'dbo.LoanHolds'))
    CREATE INDEX IX_LoanHolds_Member ON dbo.LoanHolds(MemberId, HoldStatus);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LoanHolds_Book' AND object_id = OBJECT_ID(N'dbo.LoanHolds'))
    CREATE INDEX IX_LoanHolds_Book ON dbo.LoanHolds(BookId, HoldStatus, HoldType);
GO

IF OBJECT_ID(N'dbo.Fines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Fines
    (
        FineId      INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_Fines PRIMARY KEY,
        FineCode    VARCHAR(30) NOT NULL
            CONSTRAINT UQ_Fines_Code UNIQUE,
        MemberId    INT NOT NULL
            CONSTRAINT FK_Fines_Members REFERENCES dbo.Members(MemberId),
        LoanItemId  INT NULL
            CONSTRAINT FK_Fines_LoanItems REFERENCES dbo.LoanItems(LoanItemId),
        FineType    VARCHAR(20) NOT NULL
            CONSTRAINT CK_Fines_Type CHECK (FineType IN ('Overdue', 'Damaged', 'Lost', 'Other')),
        Amount      DECIMAL(18,2) NOT NULL
            CONSTRAINT CK_Fines_Amount CHECK (Amount > 0),
        FineStatus  VARCHAR(20) NOT NULL
            CONSTRAINT DF_Fines_Status DEFAULT ('Unpaid')
            CONSTRAINT CK_Fines_Status CHECK (FineStatus IN ('Unpaid', 'Paid', 'Waived')),
        CreatedAt   DATETIME2(0) NOT NULL
            CONSTRAINT DF_Fines_CreatedAt DEFAULT (SYSDATETIME()),
        PaidAt      DATETIME2(0) NULL,
        Reason      NVARCHAR(500) NULL,

        CONSTRAINT CK_Fines_PaidAt CHECK (
            (FineStatus = 'Unpaid' AND PaidAt IS NULL)
            OR (FineStatus IN ('Paid', 'Waived') AND PaidAt IS NOT NULL)
        )
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Fines_Member_Status' AND object_id = OBJECT_ID(N'dbo.Fines'))
    CREATE INDEX IX_Fines_Member_Status ON dbo.Fines(MemberId, FineStatus);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Fines_Status_Created' AND object_id = OBJECT_ID(N'dbo.Fines'))
    CREATE INDEX IX_Fines_Status_Created ON dbo.Fines(FineStatus, CreatedAt DESC);
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

INSERT INTO dbo.Publishers (PublisherName, Address, Phone, Email, Website, IsActive)
SELECT v.PublisherName, v.Address, v.Phone, v.Email, v.Website, 1
FROM (VALUES
    (N'NXB Kim Đồng',                  N'55 Quang Trung, Hai Bà Trưng, Hà Nội',                '02439434730', 'info@nxbkimdong.com.vn',     'https://nxbkimdong.com.vn'),
    (N'NXB Tổng hợp TP. Hồ Chí Minh',  N'62 Nguyễn Thị Minh Khai, Quận 1, TP. Hồ Chí Minh',    '02838225340', 'tonghop@nxbhcm.com.vn',      'https://nxbhcm.com.vn'),
    (N'NXB Văn học',                   N'18 Nguyễn Trường Tộ, Ba Đình, Hà Nội',                '02437163409', 'info@nxbvanhoc.com.vn',      'https://nxbvanhoc.com.vn'),
    (N'NXB Trẻ',                       N'161B Lý Chính Thắng, Quận 3, TP. Hồ Chí Minh',        '02839316289', 'hopthubandoc@nxbtre.com.vn', 'https://www.nxbtre.com.vn'),
    (N'NXB Hội Nhà văn',               N'65 Nguyễn Du, Hai Bà Trưng, Hà Nội',                  '02438222135', 'nxbhoinhavan@gmail.com',     'https://nxbhoinhavan.vn')
) AS v(PublisherName, Address, Phone, Email, Website)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Publishers p WHERE p.PublisherName = v.PublisherName);

INSERT INTO dbo.Languages (LanguageCode, LanguageName, IsActive)
SELECT v.Code, v.Name, 1
FROM (VALUES
    ('VN', N'Tiếng Việt'),
    ('EN', N'English')
) AS v(Code, Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Languages l WHERE l.LanguageCode = v.Code);

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE CategoryName = N'Văn học')
    INSERT INTO dbo.Categories (CategoryName, ParentCategoryId, Description, IsActive)
    VALUES (N'Văn học', NULL, N'Tác phẩm văn học trong nước và nước ngoài', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE CategoryName = N'Kỹ năng sống')
    INSERT INTO dbo.Categories (CategoryName, ParentCategoryId, Description, IsActive)
    VALUES (N'Kỹ năng sống', NULL, N'Sách phát triển bản thân, giao tiếp và ứng xử', 1);

DECLARE @CatVanHoc INT = (SELECT TOP 1 CategoryId FROM dbo.Categories WHERE CategoryName = N'Văn học');

INSERT INTO dbo.Categories (CategoryName, ParentCategoryId, Description, IsActive)
SELECT v.CategoryName, @CatVanHoc, v.Description, 1
FROM (VALUES
    (N'Văn học Việt Nam',                N'Tiểu thuyết, truyện ngắn, truyện dài của các tác giả Việt Nam'),
    (N'Văn học nước ngoài',              N'Tác phẩm văn học kinh điển và hiện đại thế giới'),
    (N'Văn học thiếu nhi',               N'Truyện dành cho thiếu nhi và tuổi mới lớn'),
    (N'Tiểu thuyết lịch sử - cách mạng', N'Tác phẩm tái hiện lịch sử và tinh thần chiến đấu')
) AS v(CategoryName, Description)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Categories c WHERE c.CategoryName = v.CategoryName);

INSERT INTO dbo.Authors (AuthorName, Biography, BirthDate, DeathDate, IsActive)
SELECT v.AuthorName, v.Biography, v.BirthDate, v.DeathDate, 1
FROM (VALUES
    (N'Phùng Quán',               N'Nhà văn, nhà thơ Việt Nam, tác giả tiểu thuyết nổi tiếng Tuổi thơ dữ dội.',                         CONVERT(DATE, '1932-01-01'), CONVERT(DATE, '1995-01-22')),
    (N'Dale Carnegie',            N'Nhà văn, diễn giả người Mỹ tiên phong trong nghệ thuật giao tiếp và phát triển bản thân.',          CONVERT(DATE, '1888-11-24'), CONVERT(DATE, '1955-11-01')),
    (N'Nikolai Ostrovsky',        N'Nhà văn Liên Xô nổi tiếng với tiểu thuyết tự truyện Thép đã tôi thế đấy.',                          CONVERT(DATE, '1904-09-29'), CONVERT(DATE, '1936-12-22')),
    (N'Tô Hoài',                  N'Nhà văn lớn của văn học hiện đại Việt Nam, nổi tiếng nhất với Dế Mèn phiêu lưu ký.',                CONVERT(DATE, '1920-09-27'), CONVERT(DATE, '2014-07-06')),
    (N'Nguyễn Nhật Ánh',          N'Nhà văn Việt Nam nổi tiếng với nhiều tác phẩm giàu cảm xúc về tuổi thơ và tuổi học trò.',           CONVERT(DATE, '1955-05-07'), NULL),
    (N'Ngô Tất Tố',               N'Nhà văn, nhà báo, nhà nghiên cứu lớn của văn học hiện thực phê phán Việt Nam.',                     CONVERT(DATE, '1894-01-01'), CONVERT(DATE, '1954-04-20')),
    (N'Nam Cao',                  N'Nhà văn hiện thực xuất sắc của văn học Việt Nam trước Cách mạng tháng Tám.',                        CONVERT(DATE, '1915-10-29'), CONVERT(DATE, '1951-11-30')),
    (N'Antoine de Saint-Exupéry', N'Nhà văn và phi công nổi tiếng người Pháp, tác giả kiệt tác Hoàng tử bé.',                           CONVERT(DATE, '1900-06-29'), CONVERT(DATE, '1944-07-31')),
    (N'Paulo Coelho',             N'Tiểu thuyết gia người Brazil nổi tiếng toàn cầu với tác phẩm Nhà giả kim.',                         CONVERT(DATE, '1947-08-24'), NULL)
) AS v(AuthorName, Biography, BirthDate, DeathDate)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Authors a WHERE a.AuthorName = v.AuthorName);

INSERT INTO dbo.Locations (LocationCode, LocationName, Floor, Room, Shelf, Description, IsActive)
SELECT v.Code, v.Name, v.Floor, v.Room, v.Shelf, v.Descr, 1
FROM (VALUES
    ('K-VHVN-A1', N'Khu Văn học Việt Nam',   N'1', N'Phòng Đọc A',    N'A1', N'Sách văn học Việt Nam hiện đại và kinh điển'),
    ('K-VHNN-A2', N'Khu Văn học nước ngoài', N'1', N'Phòng Đọc A',    N'A2', N'Tiểu thuyết dịch và văn học thế giới'),
    ('K-TN-B1',   N'Khu Thiếu nhi',          N'2', N'Phòng Thiếu nhi',N'B1', N'Truyện thiếu nhi và tuổi học trò'),
    ('K-KNS-B2',  N'Khu Kỹ năng sống',       N'2', N'Phòng Tự học B', N'B2', N'Sách phát triển bản thân và kỹ năng')
) AS v(Code, Name, Floor, Room, Shelf, Descr)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Locations l WHERE l.LocationCode = v.Code);

DECLARE @LangVN       INT = (SELECT TOP 1 LanguageId FROM dbo.Languages WHERE LanguageCode = 'VN');
DECLARE @PubKimDong   INT = (SELECT TOP 1 PublisherId FROM dbo.Publishers WHERE PublisherName = N'NXB Kim Đồng');
DECLARE @PubTongHop   INT = (SELECT TOP 1 PublisherId FROM dbo.Publishers WHERE PublisherName = N'NXB Tổng hợp TP. Hồ Chí Minh');
DECLARE @PubVanHoc    INT = (SELECT TOP 1 PublisherId FROM dbo.Publishers WHERE PublisherName = N'NXB Văn học');
DECLARE @PubTre       INT = (SELECT TOP 1 PublisherId FROM dbo.Publishers WHERE PublisherName = N'NXB Trẻ');
DECLARE @PubHoiNhaVan INT = (SELECT TOP 1 PublisherId FROM dbo.Publishers WHERE PublisherName = N'NXB Hội Nhà văn');

DECLARE @Books TABLE (
    ISBN            VARCHAR(20),
    Title           NVARCHAR(300),
    Subtitle        NVARCHAR(300),
    PublisherId     INT,
    PublicationYear SMALLINT,
    Edition         NVARCHAR(50),
    Description     NVARCHAR(MAX),
    PageCount       INT,
    CoverImagePath  NVARCHAR(500),
    AuthorName      NVARCHAR(200),
    CategoryName    NVARCHAR(150),
    LocationCode    VARCHAR(30),
    Price           DECIMAL(18,2)
);

INSERT INTO @Books
VALUES
    ('978-604-2-18641-2', N'Tuổi thơ dữ dội',                 N'Tiểu thuyết về đội thiếu niên trinh sát thành Huế', @PubKimDong,   2020, N'Tái bản lần 12', N'Tiểu thuyết lịch sử cảm động về những chiến sĩ nhỏ tuổi trong Đội Thiếu niên Trinh sát Trung đoàn Trần Cao Vân tại Huế.', 668, N'covers/tuoi-tho-du-doi.jpg',                 N'Phùng Quán',               N'Tiểu thuyết lịch sử - cách mạng', 'K-VHVN-A1', 125000),
    ('978-604-58-8789-9', N'Đắc nhân tâm',                    N'Nghệ thuật thu phục lòng người',                    @PubTongHop,   2021, N'Tái bản lần 20', N'Cuốn sách kinh điển về nghệ thuật giao tiếp, ứng xử và tạo ảnh hưởng tích cực trong công việc và cuộc sống.',           320, N'covers/dac-nhan-tam.jpg',                    N'Dale Carnegie',            N'Kỹ năng sống',                    'K-KNS-B2',  86000),
    ('978-604-9941-28-5', N'Thép đã tôi thế đấy',             N'Bản trường ca về ý chí và lý tưởng tuổi trẻ',       @PubVanHoc,    2019, N'Tái bản lần 8',  N'Tiểu thuyết kinh điển kể về cuộc đời kiên cường của Pavel Korchagin, biểu tượng của nghị lực sống.',                   544, N'covers/thep-da-toi-the-day.jpg',             N'Nikolai Ostrovsky',        N'Văn học nước ngoài',              'K-VHNN-A2', 110000),
    ('978-604-2-23415-1', N'Dế Mèn phiêu lưu ký',             N'Hành trình trưởng thành của chú Dế Mèn',            @PubKimDong,   2022, N'Tái bản lần 15', N'Tác phẩm văn học thiếu nhi kinh điển Việt Nam về những chuyến phiêu lưu kỳ thú và bài học trưởng thành.',             144, N'covers/de-men-phieu-luu-ky.jpg',             N'Tô Hoài',                  N'Văn học thiếu nhi',               'K-TN-B1',   65000),
    ('978-604-1-17822-6', N'Cho tôi xin một vé đi tuổi thơ',  N'Truyện dài về ký ức hồn nhiên tuổi thơ',            @PubTre,       2021, N'Tái bản lần 35', N'Câu chuyện hài hước và sâu lắng qua góc nhìn của cậu bé Mùi cùng nhóm bạn gợi nhắc tuổi thơ trong trẻo.',             208, N'covers/cho-toi-xin-mot-ve-di-tuoi-tho.jpg',  N'Nguyễn Nhật Ánh',          N'Văn học thiếu nhi',               'K-TN-B1',   80000),
    ('978-604-1-16234-8', N'Mắt biếc',                        N'Truyện dài về mối tình đầu làng Đo Đo',             @PubTre,       2020, N'Tái bản lần 45', N'Câu chuyện tình đơn phương day dứt của Ngạn dành cho cô bạn thuở nhỏ Hà Lan, giàu hoài niệm quê hương.',              300, N'covers/mat-biec.jpg',                        N'Nguyễn Nhật Ánh',          N'Văn học Việt Nam',                'K-VHVN-A1', 110000),
    ('978-604-323-412-1', N'Tắt đèn',                         N'Tiểu thuyết hiện thực phê phán',                    @PubVanHoc,    2020, N'Tái bản lần 10', N'Tác phẩm hiện thực kinh điển khắc họa nỗi thống khổ của người nông dân Việt Nam trước 1945 qua chị Dậu.',              196, N'covers/tat-den.jpg',                         N'Ngô Tất Tố',               N'Văn học Việt Nam',                'K-VHVN-A1', 62000),
    ('978-604-323-518-0', N'Lão Hạc',                         N'Tuyển tập truyện ngắn hiện thực xuất sắc',          @PubVanHoc,    2021, N'Tái bản lần 9',  N'Truyện ngắn nổi tiếng thể hiện sâu sắc tấm lòng yêu thương con, sự tự trọng và bi kịch người nông dân xưa.',           176, N'covers/lao-hac.jpg',                         N'Nam Cao',                  N'Văn học Việt Nam',                'K-VHVN-A1', 58000),
    ('978-604-2-25102-8', N'Hoàng tử bé',                     N'Câu chuyện triết lý dành cho trẻ em và người lớn',  @PubKimDong,   2022, N'Tái bản lần 18', N'Tác phẩm kinh điển thế giới về cuộc gặp gỡ giữa viên phi công và cậu bé đến từ tiểu hành tinh B-612.',                112, N'covers/hoang-tu-be.jpg',                     N'Antoine de Saint-Exupéry', N'Văn học thiếu nhi',               'K-TN-B1',   75000),
    ('978-604-53-9824-1', N'Nhà giả kim',                     N'Hành trình theo đuổi vận mệnh và ước mơ',           @PubHoiNhaVan, 2020, N'Tái bản lần 25', N'Câu chuyện về chàng chăn cừu Santiago đi tìm kho báu ở Kim Tự Tháp và khám phá ý nghĩa cuộc đời.',                    228, N'covers/nha-gia-kim.jpg',                     N'Paulo Coelho',             N'Văn học nước ngoài',              'K-VHNN-A2', 79000);

INSERT INTO dbo.Books (ISBN, Title, Subtitle, PublisherId, LanguageId, PublicationYear, Edition, Description, PageCount, CoverImagePath, IsActive)
SELECT d.ISBN, d.Title, d.Subtitle, d.PublisherId, @LangVN, d.PublicationYear, d.Edition, d.Description, d.PageCount, d.CoverImagePath, 1
FROM @Books d
WHERE NOT EXISTS (SELECT 1 FROM dbo.Books b WHERE b.Title = d.Title OR b.ISBN = d.ISBN);

INSERT INTO dbo.BookAuthors (BookId, AuthorId, AuthorOrder, Contribution)
SELECT b.BookId, a.AuthorId, 1, N'Tác giả chính'
FROM @Books d
JOIN dbo.Books b ON b.Title = d.Title
JOIN dbo.Authors a ON a.AuthorName = d.AuthorName
WHERE NOT EXISTS (SELECT 1 FROM dbo.BookAuthors ba WHERE ba.BookId = b.BookId AND ba.AuthorId = a.AuthorId);

INSERT INTO dbo.BookCategories (BookId, CategoryId)
SELECT b.BookId, c.CategoryId
FROM @Books d
JOIN dbo.Books b ON b.Title = d.Title
JOIN dbo.Categories c ON c.CategoryName = d.CategoryName
WHERE NOT EXISTS (SELECT 1 FROM dbo.BookCategories bc WHERE bc.BookId = b.BookId AND bc.CategoryId = c.CategoryId);

INSERT INTO dbo.BookCopies (BookId, Barcode, LocationId, AcquisitionDate, AcquisitionPrice, CopyCondition, CopyStatus)
SELECT
    b.BookId,
    CONCAT('SL-', RIGHT('000' + CAST(b.BookId AS VARCHAR(10)), 3), '-', RIGHT('00' + CAST(n.Seq AS VARCHAR(5)), 2)),
    loc.LocationId,
    CONVERT(DATE, GETDATE()),
    d.Price,
    'Good',
    'Available'
FROM @Books d
JOIN dbo.Books b ON b.Title = d.Title
JOIN dbo.Locations loc ON loc.LocationCode = d.LocationCode
CROSS JOIN (VALUES (1), (2), (3)) AS n(Seq)
WHERE NOT EXISTS (SELECT 1 FROM dbo.BookCopies existing WHERE existing.BookId = b.BookId);

INSERT INTO dbo.MemberTypes (TypeName, MaxActiveLoans, LoanPeriodDays, MaxRenewals, IsActive)
SELECT v.TypeName, v.MaxLoans, v.LoanDays, v.MaxRenewals, 1
FROM (VALUES
    (N'Sinh viên',  5,  14, 1),
    (N'Giảng viên', 10, 30, 2)
) AS v(TypeName, MaxLoans, LoanDays, MaxRenewals)
WHERE NOT EXISTS (SELECT 1 FROM dbo.MemberTypes mt WHERE mt.TypeName = v.TypeName);

DECLARE @TypeSV INT = (SELECT TOP 1 MemberTypeId FROM dbo.MemberTypes WHERE TypeName = N'Sinh viên');
DECLARE @TypeGV INT = (SELECT TOP 1 MemberTypeId FROM dbo.MemberTypes WHERE TypeName = N'Giảng viên');

INSERT INTO dbo.Members (MemberCode, MemberTypeId, FullName, DateOfBirth, Gender, Email, Phone, Address, Organization, ExpiredAt, MemberStatus, Notes)
SELECT v.Code, v.TypeId, v.FullName, v.Dob, v.Gender, v.Email, v.Phone, v.Address, v.Org, v.Exp, v.St, v.Notes
FROM (VALUES
    ('SV001', @TypeSV, N'Nguyễn Minh Anh', CONVERT(DATE, '2005-04-12'), 'Female', 'minhanh@example.edu.vn',  '0905111222', N'TP. Huế', N'Khoa CNTT',   DATEADD(YEAR, 1, CONVERT(DATE, GETDATE())), 'Active',    N'Thẻ sinh viên hoạt động'),
    ('GV001', @TypeGV, N'Trần Quốc Bảo',   CONVERT(DATE, '1988-09-20'), 'Male',   'quocbao@example.edu.vn',  '0914222333', N'TP. Huế', N'Bộ môn CNPM', DATEADD(YEAR, 2, CONVERT(DATE, GETDATE())), 'Active',    N'Thẻ giảng viên'),
    ('SV002', @TypeSV, N'Lê Hoàng Nam',    CONVERT(DATE, '2004-11-05'), 'Male',   'hoangnam@example.edu.vn', '0935333444', N'TP. Huế', N'Khoa Toán',   CONVERT(DATE, GETDATE()),                   'Suspended', N'Thẻ đang tạm khóa để kiểm thử cảnh báo tại quầy')
) AS v(Code, TypeId, FullName, Dob, Gender, Email, Phone, Address, Org, Exp, St, Notes)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Members m WHERE m.MemberCode = v.Code);

COMMIT TRANSACTION;
GO

PRINT N'=== CAI DAT HOAN TAT: LibraryManagementDB (15 bang + du lieu mau) ===';
SELECT
    (SELECT COUNT(*) FROM sys.tables WHERE schema_id = SCHEMA_ID(N'dbo')) AS TotalTables,
    (SELECT COUNT(*) FROM dbo.Publishers) AS Publishers,
    (SELECT COUNT(*) FROM dbo.Authors) AS Authors,
    (SELECT COUNT(*) FROM dbo.Categories) AS Categories,
    (SELECT COUNT(*) FROM dbo.Languages) AS Languages,
    (SELECT COUNT(*) FROM dbo.Locations) AS Locations,
    (SELECT COUNT(*) FROM dbo.Books) AS Books,
    (SELECT COUNT(*) FROM dbo.BookCopies) AS BookCopies,
    (SELECT COUNT(*) FROM dbo.MemberTypes) AS MemberTypes,
    (SELECT COUNT(*) FROM dbo.Members) AS Members;
GO
