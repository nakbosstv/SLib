using System.Data;
namespace SLib.DesktopApp;

public sealed class LibraryStore
{
    public DataSet Data { get; } = new("Library");
    public string PathName { get; }
    public LibraryStore(string path)
    {
        PathName = Path.GetFullPath(path);
        Add("Nhà xuất bản", "Tên", "Địa chỉ", "Điện thoại"); Add("Tác giả", "Tên", "Ghi chú");
        Add("Thể loại sách", "Tên"); Add("Ngôn ngữ", "Tên"); Add("Nơi lưu trữ sách", "Tên"); Add("Phân loại độc giả", "Tên");
        Add("Sách", "Tên", "Tác giả", "Nhà xuất bản", "Thể loại sách", "Ngôn ngữ", "Nơi lưu trữ sách", "Số lượng");
        Add("Độc giả", "Tên", "Phân loại độc giả", "Điện thoại", "Địa chỉ");
        Add("Phiếu mượn", "Mã độc giả", "Mã sách", "Ngày mượn", "Hạn trả", "Ngày trả");
        if (File.Exists(PathName)) Data.ReadXml(PathName, XmlReadMode.IgnoreSchema);
        Data.AcceptChanges();
    }
    void Add(string name, params string[] columns)
    {
        var t = Data.Tables.Add(name); t.Columns.Add("Mã"); foreach (var c in columns) t.Columns.Add(c);
        t.PrimaryKey = [t.Columns["Mã"]!];
    }
    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
        Data.WriteXml(PathName + ".tmp", XmlWriteMode.WriteSchema);
        if (File.Exists(PathName)) File.Copy(PathName, PathName + ".bak", true);
        File.Move(PathName + ".tmp", PathName, true); Data.AcceptChanges();
    }
    public int Active(string code) => Data.Tables["Phiếu mượn"]!.Rows.Cast<DataRow>().Count(r => r.RowState != DataRowState.Deleted && r["Mã sách"].ToString() == code && string.IsNullOrEmpty(r["Ngày trả"].ToString()));
    public void Put(string name, Dictionary<string,string> values, DataRow? original = null)
    {
        var t = Data.Tables[name]!;
        string V(string key) => values.GetValueOrDefault(key, "").Trim();
        if (V("Mã") == "" || t.Rows.Find(V("Mã")) is DataRow found && found != original) throw new Exception("Mã trống hoặc đã tồn tại.");
        if (original != null && V("Mã") != original["Mã"].ToString()) throw new Exception("Không được đổi mã.");
        if (t.Columns.Contains("Tên") && V("Tên") == "") throw new Exception("Vui lòng nhập tên.");
        foreach (DataColumn c in t.Columns)
            if (Data.Tables.Contains(c.ColumnName) && c.ColumnName != name && (V(c.ColumnName) == "" || Data.Tables[c.ColumnName]!.Rows.Find(V(c.ColumnName)) == null)) throw new Exception("Vui lòng chọn " + c.ColumnName + ".");
        if (name == "Sách" && (!int.TryParse(V("Số lượng"), out var quantity) || quantity < 0 || quantity < Active(V("Mã")))) throw new Exception("Số lượng phải không âm và không nhỏ hơn số bản đang mượn.");
        if (name == "Phiếu mượn")
        {
            if (original != null) throw new Exception("Không được sửa phiếu mượn đã lập.");
            if (Data.Tables["Độc giả"]!.Rows.Find(V("Mã độc giả")) == null || Data.Tables["Sách"]!.Rows.Find(V("Mã sách")) is not DataRow book) throw new Exception("Chọn sách và độc giả hợp lệ.");
            if (!DateTime.TryParseExact(V("Ngày mượn"), "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var start) || !DateTime.TryParseExact(V("Hạn trả"), "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var end) || start.Date > DateTime.Today || end < start) throw new Exception("Nhập ngày yyyy-MM-dd; hạn trả phải từ ngày mượn trở đi, ngày mượn không ở tương lai.");
            if (Active(V("Mã sách")) >= int.Parse(book["Số lượng"].ToString()!)) throw new Exception("Sách đã hết bản cho mượn.");
            if (V("Ngày trả") != "") throw new Exception("Phiếu mới chưa được trả sách.");
        }
        var row = original ?? t.NewRow(); var backup = original?.ItemArray;
        try { foreach (DataColumn c in t.Columns) row[c] = V(c.ColumnName); if (original == null) t.Rows.Add(row); Save(); }
        catch { if (original == null && row.Table.Rows.Contains(V("Mã"))) t.Rows.Remove(row); else if (backup != null) row.ItemArray = backup; throw; }
    }
    public void Return(DataRow row)
    {
        if (row["Ngày trả"].ToString() != "") throw new Exception("Phiếu đã trả sách.");
        row["Ngày trả"] = DateTime.Today.ToString("yyyy-MM-dd");
        try { Save(); } catch { row["Ngày trả"] = ""; throw; }
    }
    public void Delete(string name, DataRow row)
    {
        if (name == "Phiếu mượn") throw new Exception("Không xóa lịch sử mượn trả.");
        string key = name == "Sách" ? "Mã sách" : name == "Độc giả" ? "Mã độc giả" : name;
        foreach (DataTable t in Data.Tables)
            if (t.Columns.Contains(key) && t.Rows.Cast<DataRow>().Any(r => r[key].ToString() == row["Mã"].ToString())) throw new Exception("Dữ liệu đang được sử dụng, không thể xóa.");
        row.Delete(); try { Save(); } catch { row.RejectChanges(); throw; }
    }
}
