using Microsoft.Data.SqlClient;
using System.Data;
using System.Security.Cryptography;
namespace SLib.DesktopApp;
public sealed partial class SqlLibrary
{
    public int? ReaderId { get; private set; }
    public bool IsReader => ReaderId.HasValue;
    internal void EndSession() => ReaderId=null;
    void RequireStaff(){if(IsReader)throw new UnauthorizedAccessException("Tài khoản độc giả không được thực hiện chức năng quản lý.");}
    public void EnsureReaderAccounts()
    {
        RequireStaff(); Query("IF OBJECT_ID('dbo.ReaderAccounts','U') IS NULL CREATE TABLE dbo.ReaderAccounts(UserName nvarchar(100) NOT NULL PRIMARY KEY,MemberId int NOT NULL UNIQUE REFERENCES dbo.Members(MemberId),PasswordSalt varbinary(16) NOT NULL,PasswordHash varbinary(32) NOT NULL,IsActive bit NOT NULL DEFAULT 1);");
    }
    public void CreateReader(string user,string password,int member)
    {
        RequireStaff();if(string.IsNullOrWhiteSpace(user)||user.Trim().Length>100||password.Length<8)throw new Exception("Tên đăng nhập từ 1–100 ký tự, mật khẩu ít nhất 8 ký tự.");
        EnsureReaderAccounts();var salt=RandomNumberGenerator.GetBytes(16);var hash=Rfc2898DeriveBytes.Pbkdf2(password,salt,100000,HashAlgorithmName.SHA256,32);
        Query("IF NOT EXISTS(SELECT 1 FROM dbo.Members WHERE MemberId=@member AND MemberStatus='Active' AND (ExpiredAt IS NULL OR ExpiredAt>=CONVERT(date,GETDATE()))) THROW 50001,N'Thẻ độc giả không hợp lệ.',1; INSERT dbo.ReaderAccounts(UserName,MemberId,PasswordSalt,PasswordHash) VALUES(@user,@member,@salt,@hash);",new("@member",member),new("@user",user.Trim()),new("@salt",salt),new("@hash",hash));
    }
    public bool LoginReader(string user,string password)
    {
        RequireStaff();var t=Query("IF OBJECT_ID('dbo.ReaderAccounts','U') IS NOT NULL SELECT a.MemberId,a.PasswordSalt,a.PasswordHash FROM dbo.ReaderAccounts a JOIN dbo.Members m ON a.MemberId=m.MemberId WHERE a.UserName=@user AND a.IsActive=1 AND m.MemberStatus='Active' AND (m.ExpiredAt IS NULL OR m.ExpiredAt>=CONVERT(date,GETDATE()))",new SqlParameter("@user",user.Trim()));
        if(t.Rows.Count!=1)return false;var r=t.Rows[0];var hash=Rfc2898DeriveBytes.Pbkdf2(password,(byte[])r["PasswordSalt"],100000,HashAlgorithmName.SHA256,32);if(!CryptographicOperations.FixedTimeEquals(hash,(byte[])r["PasswordHash"]))return false;ReaderId=Convert.ToInt32(r["MemberId"]);return true;
    }
    public void ChangeReaderPassword(string oldPassword,string newPassword)
    {
        ValidateReader();if(newPassword.Length<8)throw new Exception("Mật khẩu mới phải có ít nhất 8 ký tự.");
        var t=CoreQuery("SELECT PasswordSalt,PasswordHash FROM dbo.ReaderAccounts WHERE MemberId=@id AND IsActive=1",new SqlParameter("@id",ReaderId));if(t.Rows.Count!=1)throw new Exception("Tài khoản không hoạt động.");
        var r=t.Rows[0];var old=Rfc2898DeriveBytes.Pbkdf2(oldPassword,(byte[])r["PasswordSalt"],100000,HashAlgorithmName.SHA256,32);if(!CryptographicOperations.FixedTimeEquals(old,(byte[])r["PasswordHash"]))throw new Exception("Mật khẩu hiện tại không đúng.");
        var salt=RandomNumberGenerator.GetBytes(16);var hash=Rfc2898DeriveBytes.Pbkdf2(newPassword,salt,100000,HashAlgorithmName.SHA256,32);CoreQuery("UPDATE dbo.ReaderAccounts SET PasswordSalt=@salt,PasswordHash=@hash WHERE MemberId=@id",new("@salt",salt),new("@hash",hash),new("@id",ReaderId));
    }
    void ValidateReader()
    {
        if(!IsReader)throw new UnauthorizedAccessException();
        var state=CoreQuery("SELECT m.MemberId FROM dbo.Members m JOIN dbo.ReaderAccounts a ON m.MemberId=a.MemberId WHERE m.MemberId=@id AND a.IsActive=1 AND m.MemberStatus='Active' AND (m.ExpiredAt IS NULL OR m.ExpiredAt>=CONVERT(date,GETDATE()))",new SqlParameter("@id",ReaderId));
        if(state.Rows.Count!=1)throw new UnauthorizedAccessException("Thẻ hoặc tài khoản không còn hoạt động. Vui lòng liên hệ nhân viên.");
    }
    DataTable ReaderList(string table)
    {
        ValidateReader();
        var id=new SqlParameter("@id",ReaderId);
        return table switch {
            "Books"=>CoreQuery("SELECT b.BookId AS [Mã sách],b.Title AS [Tên sách],b.ISBN,p.PublisherName AS [Nhà xuất bản],b.PublicationYear AS [Năm xuất bản],lang.LanguageName AS [Ngôn ngữ],b.Description AS [Mô tả],(SELECT STRING_AGG(a.AuthorName,N', ') FROM dbo.BookAuthors ba JOIN dbo.Authors a ON ba.AuthorId=a.AuthorId WHERE ba.BookId=b.BookId) AS [Tác giả],(SELECT COUNT(*) FROM dbo.BookCopies c WHERE c.BookId=b.BookId AND c.CopyStatus='Available' AND c.CopyCondition<>'Damaged') AS [Sẵn sàng] FROM dbo.Books b LEFT JOIN dbo.Publishers p ON p.PublisherId=b.PublisherId LEFT JOIN dbo.Languages lang ON lang.LanguageId=b.LanguageId WHERE b.IsActive=1"),
            "Members"=>CoreQuery("SELECT m.MemberCode AS [Mã thẻ],m.FullName AS [Họ tên],m.DateOfBirth AS [Ngày sinh],m.Email,m.Phone AS [Điện thoại],m.Address AS [Địa chỉ],mt.TypeName AS [Loại độc giả],mt.MaxActiveLoans AS [Giới hạn mượn],mt.LoanPeriodDays AS [Số ngày mượn],m.ExpiredAt AS [Hạn thẻ],m.MemberStatus AS [Trạng thái] FROM dbo.Members m JOIN dbo.MemberTypes mt ON mt.MemberTypeId=m.MemberTypeId WHERE m.MemberId=@id",id),
            "Loans"=>CoreQuery("SELECT l.LoanCode AS [Mã phiếu],b.Title AS [Tên sách],c.Barcode AS [Mã vạch],l.BorrowedAt AS [Ngày mượn],i.DueAt AS [Hạn trả],i.ReturnedAt AS [Ngày trả],CASE WHEN i.ReturnedAt IS NOT NULL THEN N'Đã trả' WHEN i.DueAt<SYSDATETIME() THEN N'Quá hạn' ELSE N'Đang mượn' END AS [Trạng thái] FROM dbo.Loans l JOIN dbo.LoanItems i ON i.LoanId=l.LoanId JOIN dbo.BookCopies c ON c.BookCopyId=i.BookCopyId JOIN dbo.Books b ON b.BookId=c.BookId WHERE l.MemberId=@id ORDER BY l.BorrowedAt DESC",id),
            _=>throw new UnauthorizedAccessException("Độc giả chỉ được tra cứu sách, hồ sơ và lịch sử của mình.")
        };
    }
}

