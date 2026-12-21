using SLib.DesktopApp;
var folder = Path.Combine(Path.GetTempPath(), "SLib-verify-" + Guid.NewGuid().ToString("N"));
var store = new LibraryStore(Path.Combine(folder, "library.xml"));
Dictionary<string,string> Values(params string[] pairs) => Enumerable.Range(0, pairs.Length / 2).ToDictionary(i => pairs[i * 2], i => pairs[i * 2 + 1]);
void Reject(Action action) { bool rejected = false; try { action(); } catch { rejected = true; } if (!rejected) throw new Exception("Expected validation rejection"); }
foreach (var name in new[] { "Nhà xuất bản", "Tác giả", "Thể loại sách", "Ngôn ngữ", "Nơi lưu trữ sách", "Phân loại độc giả" }) store.Put(name, Values("Mã", "D1", "Tên", "Mẫu"));
var book = Values("Mã", "B1", "Tên", "Sách mẫu", "Số lượng", "1", "Tác giả", "D1", "Nhà xuất bản", "D1", "Thể loại sách", "D1", "Ngôn ngữ", "D1", "Nơi lưu trữ sách", "D1");
store.Put("Sách", book); store.Put("Độc giả", Values("Mã", "R1", "Tên", "Độc giả mẫu", "Phân loại độc giả", "D1"));
Reject(() => store.Put("Sách", book));
var loan = Values("Mã", "L1", "Mã sách", "B1", "Mã độc giả", "R1", "Ngày mượn", DateTime.Today.ToString("yyyy-MM-dd"), "Hạn trả", DateTime.Today.AddDays(14).ToString("yyyy-MM-dd"));
store.Put("Phiếu mượn", loan);
if (store.Active("B1") != 1) throw new Exception("Wrong stock");
loan["Mã"] = "L2"; Reject(() => store.Put("Phiếu mượn", loan));
Reject(() => store.Delete("Sách", store.Data.Tables["Sách"]!.Rows[0]));
book["Số lượng"] = "0"; Reject(() => store.Put("Sách", book, store.Data.Tables["Sách"]!.Rows[0]));
store.Return(store.Data.Tables["Phiếu mượn"]!.Rows[0]); Reject(() => store.Return(store.Data.Tables["Phiếu mượn"]!.Rows[0]));
store.Put("Phiếu mượn", loan);
var reloaded = new LibraryStore(store.PathName); if (reloaded.Active("B1") != 1 || reloaded.Data.Tables["Phiếu mượn"]!.Rows.Count != 2) throw new Exception("Persistence failed");
Reject(() => store.Delete("Tác giả", store.Data.Tables["Tác giả"]!.Rows[0]));
Console.WriteLine("PASS: CRUD, duplicate codes, references, stock limit, return, duplicate return, persistence and backup.");
if (!File.Exists(store.PathName + ".bak")) throw new Exception("Backup missing");
var thread = new Thread(() => {
    ApplicationConfiguration.Initialize();
    foreach (System.Data.DataTable table in reloaded.Data.Tables) {
        using var form = new RecordsForm(reloaded, table.TableName);
        form.CreateControl();
        var grid = form.Controls.OfType<DataGridView>().Single();
        if (grid.DataSource is not System.Data.DataTable displayed || displayed.Rows.Count != table.Rows.Count) throw new Exception("Grid binding failed");
    }
    using var returns = new RecordsForm(reloaded, "Phiếu mượn", returns: true);
    using var lookup = new RecordsForm(reloaded, "Sách", readOnly: true);
});
thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
Console.WriteLine("PASS: all record forms construct and bind saved data.");
