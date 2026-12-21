SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

INSERT INTO dbo.Publishers (PublisherName, Address, Phone, Email, Website, IsActive)
SELECT v.PublisherName, v.Address, v.Phone, v.Email, v.Website, 1
FROM (VALUES
    (N'NXB Kim Đồng',                  N'55 Quang Trung, Hai Bà Trưng, Hà Nội',                '02439434730', 'info@nxbkimdong.com.vn',    'https://nxbkimdong.com.vn'),
    (N'NXB Tổng hợp TP. Hồ Chí Minh',  N'62 Nguyễn Thị Minh Khai, Quận 1, TP. Hồ Chí Minh',    '02838225340', 'tonghop@nxbhcm.com.vn',     'https://nxbhcm.com.vn'),
    (N'NXB Văn học',                   N'18 Nguyễn Trường Tộ, Ba Đình, Hà Nội',                '02437163409', 'info@nxbvanhoc.com.vn',     'https://nxbvanhoc.com.vn'),
    (N'NXB Trẻ',                       N'161B Lý Chính Thắng, Quận 3, TP. Hồ Chí Minh',        '02839316289', 'hopthubandoc@nxbtre.com.vn','https://www.nxbtre.com.vn'),
    (N'NXB Hội Nhà văn',               N'65 Nguyễn Du, Hai Bà Trưng, Hà Nội',                  '02438222135', 'nxbhoinhavan@gmail.com',    'https://nxbhoinhavan.vn')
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
    ('K-VHVN-A1', N'Khu Văn học Việt Nam',  N'1', N'Phòng Đọc A', N'A1', N'Sách văn học Việt Nam hiện đại và kinh điển'),
    ('K-VHNN-A2', N'Khu Văn học nước ngoài',N'1', N'Phòng Đọc A', N'A2', N'Tiểu thuyết dịch và văn học thế giới'),
    ('K-TN-B1',   N'Khu Thiếu nhi',         N'2', N'Phòng Thiếu nhi', N'B1', N'Truyện thiếu nhi và tuổi học trò'),
    ('K-KNS-B2',  N'Khu Kỹ năng sống',      N'2', N'Phòng Tự học B', N'B2', N'Sách phát triển bản thân và kỹ năng')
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
    ('SV001', @TypeSV, N'Nguyễn Minh Anh', CONVERT(DATE, '2005-04-12'), 'Female', 'minhanh@example.edu.vn', '0905111222', N'TP. Huế', N'Khoa CNTT', DATEADD(YEAR, 1, CONVERT(DATE, GETDATE())), 'Active', N'Thẻ sinh viên hoạt động'),
    ('GV001', @TypeGV, N'Trần Quốc Bảo',   CONVERT(DATE, '1988-09-20'), 'Male',   'quocbao@example.edu.vn', '0914222333', N'TP. Huế', N'Bộ môn CNPM', DATEADD(YEAR, 2, CONVERT(DATE, GETDATE())), 'Active', N'Thẻ giảng viên'),
    ('SV002', @TypeSV, N'Lê Hoàng Nam',    CONVERT(DATE, '2004-11-05'), 'Male',   'hoangnam@example.edu.vn','0935333444', N'TP. Huế', N'Khoa Toán', CONVERT(DATE, GETDATE()), 'Suspended', N'Thẻ đang tạm khóa để demo cảnh báo tại quầy')
) AS v(Code, TypeId, FullName, Dob, Gender, Email, Phone, Address, Org, Exp, St, Notes)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Members m WHERE m.MemberCode = v.Code);

COMMIT TRANSACTION;
PRINT N'SLib demo seed data loaded successfully.';
GO
