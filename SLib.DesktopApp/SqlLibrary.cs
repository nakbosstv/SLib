using Microsoft.Data.SqlClient;
using System.Data;
namespace SLib.DesktopApp;
public sealed partial class SqlLibrary
{
    public string ConnectionString { get; set; } = @"Server=.\SQLEXPRESS;Database=LibraryManagementDB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5";
    public static readonly Dictionary<string,string> Tables = new() { ["Nhà xuất bản"]="Publishers", ["Tác giả"]="Authors", ["Thể loại sách"]="Categories", ["Ngôn ngữ"]="Languages", ["Nơi lưu trữ sách"]="Locations", ["Phân loại độc giả"]="MemberTypes", ["Sách"]="Books", ["Độc giả"]="Members", ["Phiếu mượn"]="Loans", ["Bản sách"]="BookCopies", ["Tác giả của sách"]="BookAuthors", ["Thể loại của sách"]="BookCategories", ["Chi tiết mượn trả"]="LoanItems" };
    public static string Quote(string s) => "[" + s.Replace("]", "]]") + "]";
    SqlConnection Connect() { var c = new SqlConnection(ConnectionString); try { c.Open(); return c; } catch { c.Dispose(); throw; } }
    public DataTable Query(string sql, params SqlParameter[] parameters) { RequireStaff(); return CoreQuery(sql, parameters); }
    DataTable CoreQuery(string sql, params SqlParameter[] parameters) { using var c = Connect(); using var cmd = new SqlCommand(sql,c); cmd.Parameters.AddRange(parameters); using var adapter = new SqlDataAdapter(cmd); var t = new DataTable(); adapter.Fill(t); return t; }
    public DataTable List(string table) { CheckTable(table); if(IsReader) return ReaderList(table); return Query("SELECT * FROM dbo." + Quote(table)); }
    static void CheckTable(string table) { if (!Tables.ContainsValue(table)) throw new Exception("Bảng không hợp lệ."); }
    public DataTable Columns(string table) => Query("SELECT c.COLUMN_NAME,c.DATA_TYPE,c.IS_NULLABLE,c.COLUMN_DEFAULT,COLUMNPROPERTY(OBJECT_ID('dbo.'+c.TABLE_NAME),c.COLUMN_NAME,'IsIdentity') AS IsIdentity, CASE WHEN k.COLUMN_NAME IS NULL THEN 0 ELSE 1 END AS IsKey FROM INFORMATION_SCHEMA.COLUMNS c LEFT JOIN (SELECT ku.TABLE_NAME,ku.COLUMN_NAME FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE ku JOIN INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc ON ku.CONSTRAINT_NAME=tc.CONSTRAINT_NAME WHERE tc.CONSTRAINT_TYPE='PRIMARY KEY') k ON k.TABLE_NAME=c.TABLE_NAME AND k.COLUMN_NAME=c.COLUMN_NAME WHERE c.TABLE_SCHEMA='dbo' AND c.TABLE_NAME=@table ORDER BY c.ORDINAL_POSITION",new SqlParameter("@table",table));
    public DataTable ForeignKeys(string table) => Query("SELECT pc.name AS Col,rt.name AS RefTable,rc.name AS RefCol FROM sys.foreign_key_columns fk JOIN sys.tables pt ON pt.object_id=fk.parent_object_id JOIN sys.columns pc ON pc.object_id=pt.object_id AND pc.column_id=fk.parent_column_id JOIN sys.tables rt ON rt.object_id=fk.referenced_object_id JOIN sys.columns rc ON rc.object_id=rt.object_id AND rc.column_id=fk.referenced_column_id WHERE pt.name=@table",new SqlParameter("@table",table));
    public void Save(string table, DataTable schema, Dictionary<string,object?> values, DataRow? original)
    {
        RequireStaff(); CheckTable(table); if (table is "Loans" or "LoanItems") throw new Exception("Dùng chức năng mượn/trả để cập nhật phiếu.");
        using var connection = Connect();
        ValidateDomainConstraintsBeforeSave(connection, table, values, original);
        using var command = connection.CreateCommand();
        SaveRow(command, table, schema, values, original);
    }

    static int? SaveRow(SqlCommand cmd, string table, DataTable schema, Dictionary<string,object?> values, DataRow? original, bool returnIdentity = false)
    {
        var keys = schema.Rows.Cast<DataRow>().Where(r => Convert.ToInt32(r["IsKey"]) == 1).Select(r=>r["COLUMN_NAME"].ToString()!).ToList();
        var columns = values.Keys.ToList();
        if (original == null) cmd.CommandText = columns.Count == 0 ? $"INSERT INTO dbo.{Quote(table)} DEFAULT VALUES" : $"INSERT INTO dbo.{Quote(table)} ({string.Join(",", columns.Select(Quote))}) VALUES ({string.Join(",", columns.Select((_,i)=>"@p"+i))})";
        else {
            columns = columns.Where(k=>!keys.Contains(k)).ToList();
            var sets = columns.Select((k,i)=>Quote(k)+"=@p"+i).ToList();
            if (table == "Books" && !columns.Contains("UpdatedAt")) sets.Add("[UpdatedAt]=SYSDATETIME()");
            cmd.CommandText = $"UPDATE dbo.{Quote(table)} SET {string.Join(",",sets)} WHERE {string.Join(" AND ",keys.Select((k,i)=>Quote(k)+"=@k"+i))}";
            for(int i=0;i<keys.Count;i++) cmd.Parameters.AddWithValue("@k"+i,original[keys[i]]);
        }
        for(int i=0;i<columns.Count;i++) cmd.Parameters.AddWithValue("@p"+i,values[columns[i]] ?? DBNull.Value);
        if (returnIdentity)
        {
            cmd.CommandText += "; SELECT CONVERT(int, SCOPE_IDENTITY());";
            return (int)cmd.ExecuteScalar()!;
        }
        if(cmd.ExecuteNonQuery()!=1) throw new Exception("Dữ liệu đã thay đổi. Hãy làm mới.");
        return null;
    }
    public void Delete(string table, DataTable schema, DataRow row)
    {
        RequireStaff(); CheckTable(table); if(table is "Loans" or "LoanItems") throw new Exception("Giữ lại lịch sử mượn trả.");
        var keys=schema.Rows.Cast<DataRow>().Where(r=>Convert.ToInt32(r["IsKey"])==1).Select(r=>r["COLUMN_NAME"].ToString()!).ToList();
        if(keys.Count==0) throw new Exception("Không xác định được khóa chính.");
        using var c=Connect();
        if (table == "Members") EnsureMemberHasNoOpenObligations(c, Convert.ToInt32(row["MemberId"]), "xóa hồ sơ độc giả");
        using var cmd=c.CreateCommand(); cmd.CommandText=$"DELETE FROM dbo.{Quote(table)} WHERE {string.Join(" AND ",keys.Select((k,i)=>Quote(k)+"=@k"+i))}";
        for(int i=0;i<keys.Count;i++)cmd.Parameters.AddWithValue("@k"+i,row[keys[i]]); cmd.ExecuteNonQuery();
    }
    public void Borrow(int member, int copy, DateTime due)
    {
        RequireStaff();
        using var c=Connect(); using var tx=c.BeginTransaction(IsolationLevel.Serializable);
        object? Scalar(string sql,params SqlParameter[] p) { using var cmd=new SqlCommand(sql,c,tx);cmd.Parameters.AddRange(p);return cmd.ExecuteScalar(); }
        var memberType = Scalar("SELECT MemberTypeId FROM dbo.Members WITH(UPDLOCK,HOLDLOCK) WHERE MemberId=@id AND MemberStatus='Active' AND (ExpiredAt IS NULL OR ExpiredAt>=CONVERT(date,GETDATE()))",new SqlParameter("@id",member));
        if(memberType==null)throw new Exception("Thẻ độc giả không hoạt động hoặc hết hạn.");
        int max=Convert.ToInt32(Scalar("SELECT MaxActiveLoans FROM dbo.MemberTypes WHERE MemberTypeId=@id AND IsActive=1",new SqlParameter("@id",memberType)) ?? 0);
        int active=Convert.ToInt32(Scalar("SELECT COUNT(*) FROM dbo.LoanItems i JOIN dbo.Loans l ON l.LoanId=i.LoanId WHERE l.MemberId=@id AND i.ItemStatus='Borrowed' AND i.ReturnedAt IS NULL",new SqlParameter("@id",member)));
        int days=Convert.ToInt32(Scalar("SELECT LoanPeriodDays FROM dbo.MemberTypes WHERE MemberTypeId=@id",new SqlParameter("@id",memberType)));
        if(active>=max)throw new Exception("Độc giả đã đạt giới hạn mượn.");
        if(due.Date<DateTime.Today || (due.Date-DateTime.Today).Days>days)throw new Exception($"Hạn trả phải trong khoảng hôm nay đến {days} ngày theo loại độc giả.");
        if(Scalar("SELECT BookCopyId FROM dbo.BookCopies WITH(UPDLOCK,HOLDLOCK) WHERE BookCopyId=@id AND CopyStatus='Available' AND CopyCondition<>'Damaged' AND EXISTS(SELECT 1 FROM dbo.Books b WHERE b.BookId=BookCopies.BookId AND b.IsActive=1)",new SqlParameter("@id",copy))==null)throw new Exception("Bản sách không sẵn sàng.");
        var loan=Scalar("INSERT dbo.Loans(LoanCode,MemberId) OUTPUT INSERTED.LoanId VALUES(@code,@member)",new SqlParameter("@code","PM"+Guid.NewGuid().ToString("N")[..20]),new SqlParameter("@member",member));
        Scalar("INSERT dbo.LoanItems(LoanId,BookCopyId,DueAt) VALUES(@loan,@copy,@due); UPDATE dbo.BookCopies SET CopyStatus='OnLoan' WHERE BookCopyId=@copy",new SqlParameter("@loan",loan),new SqlParameter("@copy",copy),new SqlParameter("@due",due.Date.AddDays(1).AddTicks(-TimeSpan.TicksPerSecond)));
        tx.Commit();
    }
    public void Return(int item,string condition)
    {
        RequireStaff();
        if(!new[]{"New","Good","Fair","Damaged"}.Contains(condition))throw new Exception("Tình trạng sách không hợp lệ.");
        using var c=Connect(); using var tx=c.BeginTransaction(IsolationLevel.Serializable);
        using var cmd=new SqlCommand("DECLARE @copy int,@loan int; SELECT @copy=BookCopyId,@loan=LoanId FROM dbo.LoanItems WITH(UPDLOCK,HOLDLOCK) WHERE LoanItemId=@id AND ItemStatus='Borrowed' AND ReturnedAt IS NULL; IF @copy IS NULL THROW 50001,N'Phiếu không còn sách đang mượn.',1; UPDATE dbo.LoanItems SET ItemStatus='Returned',ReturnedAt=SYSDATETIME(),ReturnCondition=@condition WHERE LoanItemId=@id; UPDATE dbo.BookCopies SET CopyStatus=CASE WHEN @condition='Damaged' THEN 'Withdrawn' ELSE 'Available' END,CopyCondition=@condition WHERE BookCopyId=@copy; IF NOT EXISTS(SELECT 1 FROM dbo.LoanItems WHERE LoanId=@loan AND ReturnedAt IS NULL) UPDATE dbo.Loans SET LoanStatus='Completed' WHERE LoanId=@loan;",c,tx);
        cmd.Parameters.AddWithValue("@id",item);cmd.Parameters.AddWithValue("@condition",condition);cmd.ExecuteNonQuery();tx.Commit();
    }
}



