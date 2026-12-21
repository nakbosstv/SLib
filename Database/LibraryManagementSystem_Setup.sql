IF DB_ID(N'LibraryManagementDB') IS NULL
BEGIN
    CREATE DATABASE LibraryManagementDB;
END;
GO

USE LibraryManagementDB;
GO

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
GO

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
        CHECK (DeathDate IS NULL OR BirthDate IS NULL
               OR DeathDate >= BirthDate)
);
GO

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
        CHECK (ParentCategoryId IS NULL
               OR ParentCategoryId <> CategoryId)
);
GO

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
GO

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
        CHECK (PublicationYear IS NULL
               OR PublicationYear BETWEEN 1000 AND 9999),

    CONSTRAINT CK_Books_PageCount
        CHECK (PageCount IS NULL OR PageCount > 0)
);
GO

CREATE UNIQUE INDEX UX_Books_ISBN
ON dbo.Books(ISBN)
WHERE ISBN IS NOT NULL;
GO

CREATE INDEX IX_Books_Title
ON dbo.Books(Title);
GO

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
GO

CREATE INDEX IX_BookAuthors_AuthorId
ON dbo.BookAuthors(AuthorId);
GO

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
GO

CREATE INDEX IX_BookCategories_CategoryId
ON dbo.BookCategories(CategoryId);
GO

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
GO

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
        CHECK (CopyCondition IN
               ('New', 'Good', 'Fair', 'Damaged')),

    CONSTRAINT CK_BookCopies_Status
        CHECK (CopyStatus IN
               ('Available', 'OnLoan', 'Reserved',
                'Lost', 'Withdrawn')),

    CONSTRAINT CK_BookCopies_AcquisitionPrice
        CHECK (AcquisitionPrice IS NULL
               OR AcquisitionPrice >= 0)
);
GO

CREATE INDEX IX_BookCopies_BookId_Status
ON dbo.BookCopies(BookId, CopyStatus);
GO

CREATE INDEX IX_BookCopies_LocationId
ON dbo.BookCopies(LocationId);
GO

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
GO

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
        CHECK (Gender IS NULL
               OR Gender IN ('Male', 'Female', 'Other')),

    CONSTRAINT CK_Members_Status
        CHECK (MemberStatus IN
               ('Active', 'Suspended', 'Expired', 'Closed')),

    CONSTRAINT CK_Members_ExpiredAt
        CHECK (ExpiredAt IS NULL
               OR ExpiredAt >= CONVERT(DATE, RegisteredAt))
);
GO

CREATE INDEX IX_Members_FullName
ON dbo.Members(FullName);
GO

CREATE INDEX IX_Members_MemberTypeId
ON dbo.Members(MemberTypeId);
GO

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
        CHECK (LoanStatus IN
               ('Active', 'Completed', 'Cancelled'))
);
GO

CREATE INDEX IX_Loans_MemberId_BorrowedAt
ON dbo.Loans(MemberId, BorrowedAt DESC);
GO

CREATE INDEX IX_Loans_Status
ON dbo.Loans(LoanStatus);
GO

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
        CHECK (ItemStatus IN
               ('Borrowed', 'Returned', 'Lost')),

    CONSTRAINT CK_LoanItems_ReturnedAt
        CHECK (
            (ItemStatus = 'Borrowed' AND ReturnedAt IS NULL)
            OR
            (ItemStatus IN ('Returned', 'Lost')
             AND ReturnedAt IS NOT NULL)
        ),

    CONSTRAINT CK_LoanItems_ReturnCondition
        CHECK (ReturnCondition IS NULL
               OR ReturnCondition IN
                  ('New', 'Good', 'Fair', 'Damaged'))
);
GO

CREATE UNIQUE INDEX UX_LoanItems_ActiveCopy
ON dbo.LoanItems(BookCopyId)
WHERE ReturnedAt IS NULL
  AND ItemStatus = 'Borrowed';
GO

CREATE INDEX IX_LoanItems_LoanId
ON dbo.LoanItems(LoanId);
GO

CREATE INDEX IX_LoanItems_DueAt
ON dbo.LoanItems(DueAt)
WHERE ReturnedAt IS NULL;
GO

CREATE INDEX IX_LoanItems_BookCopyId
ON dbo.LoanItems(BookCopyId);
GO

PRINT N'LibraryManagementDB: Level 1 tables created.';
GO