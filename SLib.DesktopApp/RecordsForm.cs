using System.Data;
using System.Text;
namespace SLib.DesktopApp;

public sealed class RecordsForm : Form
{
    readonly LibraryStore store; readonly string name; readonly DataGridView grid = new(); readonly TextBox search = new();
    public RecordsForm(LibraryStore store, string name, bool readOnly = false, bool returns = false)
    {
        this.store = store; this.name = name; Text = returns ? "Trả sách" : name; Width = 1150; Height = 650;
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(6) };
        bar.Controls.Add(new Label { Text = "Tìm kiếm", AutoSize = true }); search.Width = 230; bar.Controls.Add(search);
        void Button(string text, Action action) { var b = new Button { Text = text, AutoSize = true }; b.Click += (_, _) => { try { action(); } catch (Exception e) { MessageBox.Show(this, e.Message, "Thông báo"); } }; bar.Controls.Add(b); }
        if (!readOnly && !returns)
        {
            Button("Bổ sung", () => Edit(null));
            if (name != "Phiếu mượn") { Button("Sửa", () => Edit(Current())); Button("Xóa", () => { var row = Original(); if (MessageBox.Show(this, "Xóa bản ghi đã chọn?", "Xác nhận", MessageBoxButtons.YesNo) == DialogResult.Yes) store.Delete(name, row); RefreshRows(); }); }
        }
        if (returns) Button("Trả sách", () => { var row = Original(); if (MessageBox.Show(this, "Xác nhận đã nhận lại sách?", "Trả sách", MessageBoxButtons.YesNo) == DialogResult.Yes) store.Return(row); RefreshRows(); });
        Button("Làm mới", RefreshRows); Button("Xuất CSV", Export);
        grid.Dock = DockStyle.Fill; grid.ReadOnly = true; grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        Controls.Add(grid); Controls.Add(bar); search.TextChanged += (_, _) => RefreshRows(); Activated += (_, _) => RefreshRows(); RefreshRows();
    }
    DataRow Current() => (grid.CurrentRow?.DataBoundItem as DataRowView)?.Row ?? throw new Exception("Vui lòng chọn bản ghi.");
    void RefreshRows()
    {
        var table = store.Data.Tables[name]!; var query = search.Text.Trim();
        var result = table.Clone();
        foreach (DataRow row in table.Rows) if (row.ItemArray.Any(v => (v?.ToString() ?? "").Contains(query, StringComparison.CurrentCultureIgnoreCase))) result.ImportRow(row);
        grid.DataSource = result;
    }
    DataRow Original() => store.Data.Tables[name]!.Rows.Find(Current()["Mã"]) ?? throw new Exception("Bản ghi đã bị xóa. Hãy làm mới.");
    void Export()
    {
        using var file = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = name + ".csv" }; if (file.ShowDialog(this) != DialogResult.OK) return;
        string Escape(object? value) => "\"" + (value?.ToString() ?? "").Replace("\"", "\"\"") + "\"";
        var table = (DataTable)grid.DataSource!; var lines = new List<string> { string.Join(",", table.Columns.Cast<DataColumn>().Select(c => Escape(c.ColumnName))) };
        lines.AddRange(table.Rows.Cast<DataRow>().Select(r => string.Join(",", r.ItemArray.Select(Escape)))); File.WriteAllLines(file.FileName, lines, new UTF8Encoding(true));
    }
    void Edit(DataRow? selected)
    {
        var original = selected == null ? null : Original(); var table = store.Data.Tables[name]!;
        using var dialog = new Form { Text = (original == null ? "Bổ sung " : "Sửa ") + name, Width = 650, Height = 650, StartPosition = FormStartPosition.CenterParent };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true, Padding = new Padding(15) }; layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); dialog.Controls.Add(layout);
        var inputs = new Dictionary<string, Control>();
        foreach (DataColumn col in table.Columns)
        {
            if (col.ColumnName == "Ngày trả") continue;
            Control input; var reference = col.ColumnName == "Mã sách" ? "Sách" : col.ColumnName == "Mã độc giả" ? "Độc giả" : col.ColumnName;
            if (store.Data.Tables.Contains(reference) && reference != name)
            {
                var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 400, DisplayMember = "Label", ValueMember = "Code" };
                var options = store.Data.Tables[reference]!.Rows.Cast<DataRow>().Select(r => new { Code = r["Mã"].ToString()!, Label = r["Mã"] + " — " + r["Tên"] }).ToList();
                options.Insert(0, new { Code = "", Label = "— Chọn —" }); combo.DataSource = options; combo.SelectedValue = original?[col.ColumnName].ToString() ?? ""; input = combo;
            }
            else input = new TextBox { Width = 400, Text = original?[col.ColumnName].ToString() ?? (col.ColumnName == "Mã" ? Guid.NewGuid().ToString("N")[..8].ToUpperInvariant() : col.ColumnName == "Ngày mượn" ? DateTime.Today.ToString("yyyy-MM-dd") : col.ColumnName == "Hạn trả" ? DateTime.Today.AddDays(14).ToString("yyyy-MM-dd") : col.ColumnName == "Số lượng" ? "1" : "") };
            if (original != null && col.ColumnName == "Mã") input.Enabled = false;
            inputs[col.ColumnName] = input; layout.Controls.Add(new Label { Text = col.ColumnName, AutoSize = true }); layout.Controls.Add(input);
        }
        var save = new Button { Text = "Lưu", AutoSize = true }; layout.Controls.Add(save); dialog.AcceptButton = save;
        save.Click += (_, _) => { try { store.Put(name, inputs.ToDictionary(p => p.Key, p => p.Value is ComboBox c ? c.SelectedValue?.ToString() ?? "" : p.Value.Text.Trim()), original); dialog.DialogResult = DialogResult.OK; } catch (Exception e) { MessageBox.Show(dialog, e.Message, "Không thể lưu"); } };
        if (dialog.ShowDialog(this) == DialogResult.OK) RefreshRows();
    }
}

