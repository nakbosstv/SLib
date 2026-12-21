using Microsoft.Data.SqlClient;
using SLib.DesktopApp;
using System.Text.RegularExpressions;
var password=Environment.GetEnvironmentVariable("SLIB_TEST_PASSWORD")??throw new Exception("Set SLIB_TEST_PASSWORD locally.");
var name="SLib_Verify_"+Guid.NewGuid().ToString("N");
var builder=new SqlConnectionStringBuilder{DataSource=@".\SQLEXPRESS",InitialCatalog="master",UserID="sa",Password=password,TrustServerCertificate=true};
using var connection=new SqlConnection(builder.ConnectionString);connection.Open();
try {
    var script=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"../../../../Database/LibraryManagementSystem_Setup.sql")).Replace("LibraryManagementDB",name);
    foreach(var batch in Regex.Split(script,@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase))if(!string.IsNullOrWhiteSpace(batch)){using var cmd=new SqlCommand(batch,connection);cmd.ExecuteNonQuery();}
    builder.InitialCatalog=name;var db=new SqlLibrary{ConnectionString=builder.ConnectionString};
    db.Query("INSERT dbo.MemberTypes(TypeName,MaxActiveLoans,LoanPeriodDays) VALUES(N'Test',1,14); INSERT dbo.Members(MemberCode,MemberTypeId,FullName) VALUES('R1',1,N'Reader One'),('R2',1,N'Private Reader Two'); INSERT dbo.Books(Title) VALUES(N'Test Book'); INSERT dbo.BookCopies(BookId,Barcode) VALUES(1,'C1'),(1,'C2');");
    foreach(var table in SqlLibrary.Tables.Values){if(db.Columns(table).Rows.Count==0)throw new Exception("Missing schema "+table);db.ForeignKeys(table);db.List(table);}
    db.Query("INSERT dbo.Authors(AuthorName) VALUES(N'Bulk One'),(N'Bulk Two'),(N'Untouched');");
    if(db.SetActive("Authors", new[]{1,2,2}, false)!=2) throw new Exception("Duplicate bulk identifiers not deduplicated");
    var authors=db.List("Authors");
    if(Convert.ToBoolean(authors.Rows[0]["IsActive"]) || Convert.ToBoolean(authors.Rows[1]["IsActive"]) || !Convert.ToBoolean(authors.Rows[2]["IsActive"])) throw new Exception("Bulk change affected wrong rows");
    db.SetActive("Authors",new[]{1,2},true);
    bool rolledBack=false;
    try{db.SetActive("Authors",new[]{1,int.MaxValue},false);}catch(InvalidOperationException){rolledBack=true;}
    if(!rolledBack || !Convert.ToBoolean(db.List("Authors").Rows[0]["IsActive"]))throw new Exception("Bulk rollback failed");
    try{db.SetActive("Members",new[]{1},false);throw new Exception("Unsupported table accepted");}catch(InvalidOperationException){}
    Console.WriteLine("PASS: selected rows only, duplicate ids, reactivation, all-or-nothing rollback, unsupported table.");
    db.CreateReader("reader1","Test-password-1",1);db.CreateReader("reader2","Test-password-2",2);
    db.Borrow(1,1,DateTime.Today.AddDays(14));db.Borrow(2,2,DateTime.Today.AddDays(14));
    void Denied(Action action){try{action();}catch(UnauthorizedAccessException){return;}throw new Exception("Authorization bypass");}
    if(db.LoginReader("reader1","wrong"))throw new Exception("Wrong password accepted");
    if(!db.LoginReader("reader1","Test-password-1"))throw new Exception("Login failed");
    if(db.List("Members").Rows.Count!=1||db.List("Members").Rows[0]["Họ tên"].ToString()!="Reader One")throw new Exception("Profile isolation failed");
    if(db.List("Loans").Rows.Count!=1)throw new Exception("History isolation failed");
    if(db.List("Books").Rows.Count!=1)throw new Exception("Catalog failed");
    Denied(()=>db.SetActive("Authors",new[]{1,2},false)); Denied(()=>db.List("LoanItems"));Denied(()=>db.List("Publishers"));Denied(()=>db.Query("SELECT * FROM dbo.Members"));Denied(()=>db.Borrow(1,2,DateTime.Today));Denied(()=>db.Return(1,"Good"));Denied(()=>db.CreateReader("bad","Password123",2));Denied(()=>db.Delete("Books",new(),new System.Data.DataTable().NewRow()));Denied(()=>db.Save("Books",new(),new(),null));
    db.ChangeReaderPassword("Test-password-1","Changed-password-1");
    var fresh=new SqlLibrary{ConnectionString=builder.ConnectionString};
    if(fresh.LoginReader("reader1","Test-password-1")||!fresh.LoginReader("reader1","Changed-password-1"))throw new Exception("Password change failed");
    var staff=new SqlLibrary{ConnectionString=builder.ConnectionString};staff.Query("UPDATE dbo.Members SET MemberStatus='Suspended' WHERE MemberId=1");
    Denied(()=>fresh.List("Members"));
    var blocked=new SqlLibrary{ConnectionString=builder.ConnectionString};if(blocked.LoginReader("reader1","Changed-password-1"))throw new Exception("Suspended reader accepted");
    staff.Return(1,"Good");
    Console.WriteLine("PASS: SQL schema, borrow/return, reader login, wrong password, own profile/history, catalog, management denial, password change, suspended reader.");
    Exception? error=null;var thread=new Thread(()=>{try{ApplicationConfiguration.Initialize();foreach(var title in new[]{"Sách","Độc giả","Phiếu mượn"}){using var form=new DatabaseView(fresh,title);form.CreateControl();if(form.Controls.OfType<FlowLayoutPanel>().SelectMany(p=>p.Controls.OfType<Button>()).Any(b=>b.Text is "Thêm mới" or "Sửa" or "Xóa" or "Nhận trả sách" or "Ngừng hoạt động" or "Kích hoạt"))throw new Exception("Reader editing controls visible");}}catch(Exception e){error=e;}});thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();if(error!=null)throw error;
    Console.WriteLine("PASS: reader screens contain no management actions.");
} finally {
    connection.ChangeDatabase("master");SqlConnection.ClearAllPools();
    if(!Regex.IsMatch(name,@"^SLib_Verify_[a-f0-9]{32}$"))throw new Exception("Invalid test cleanup target");
    using var cleanup=new SqlCommand($"ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}];",connection);cleanup.ExecuteNonQuery();
}

