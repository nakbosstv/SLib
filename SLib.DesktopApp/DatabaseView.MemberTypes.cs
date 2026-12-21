using System.Data;
using Microsoft.Data.SqlClient;

namespace SLib.DesktopApp;

public sealed partial class DatabaseView
{
    string? EditMemberType(IWin32Window owner, DataTable columns, DataRow? original)
    {
        using var dialog = ModernTheme.CreateDialog(original == null ? "Thêm loại độc giả" : "Chỉnh sửa loại độc giả", 520, 390);
        var fields = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(24, 16, 24, 12),
            BackColor = ModernTheme.Canvas
        };

        NumericUpDown Number(string column, int defaultValue, int minimum)
        {
            var n = new NumericUpDown
            {
                Minimum = minimum,
                Maximum = int.MaxValue,
                Value = original?.Field<int>(column) ?? defaultValue,
                Dock = DockStyle.Top
            };
            ModernTheme.StyleInput(n);
            return n;
        }

        var name = new TextBox { MaxLength = 100, Text = original?.Field<string>("TypeName") ?? "", Dock = DockStyle.Top };
        ModernTheme.StyleInput(name);
        var maxLoans = Number("MaxActiveLoans", 3, 0);
        var loanDays = Number("LoanPeriodDays", 14, 1);
        var maxRenewals = Number("MaxRenewals", 0, 0);
        var active = new CheckBox
        {
            Text = "Cho phép sử dụng loại độc giả này",
            Checked = original?.Field<bool>("IsActive") ?? true,
            AutoSize = true,
            Margin = new Padding(0, 12, 0, 0)
        };

        var numbersRow = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 3, Height = 64, Margin = new Padding(0, 6, 0, 0), BackColor = ModernTheme.Canvas };
        numbersRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
        numbersRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
        numbersRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.4f));

        static Panel MiniField(string label, Control input)
        {
            var p = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 10, 0), BackColor = ModernTheme.Canvas };
            var lbl = ModernTheme.FieldLabel(label);
            lbl.Dock = DockStyle.Top;
            p.Controls.Add(input);
            p.Controls.Add(lbl);
            return p;
        }

        numbersRow.Controls.Add(MiniField("Mượn tối đa", maxLoans), 0, 0);
        numbersRow.Controls.Add(MiniField("Số ngày mượn", loanDays), 1, 0);
        numbersRow.Controls.Add(MiniField("Gia hạn tối đa", maxRenewals), 2, 0);

        fields.Controls.Add(ModernTheme.FieldLabel("Tên loại độc giả", true));
        fields.Controls.Add(name);
        fields.Controls.Add(numbersRow);
        fields.Controls.Add(active);

        var cancel = ModernTheme.SecondaryButton("Hủy");
        cancel.DialogResult = DialogResult.Cancel;
        var save = ModernTheme.PrimaryButton("Lưu thay đổi", 120);
        dialog.Controls.Add(fields);
        dialog.Controls.Add(ModernTheme.CreateDialogFooter(save, cancel));
        dialog.AcceptButton = save;
        dialog.CancelButton = cancel;

        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(name.Text))
            {
                MessageBox.Show(dialog, "Vui lòng nhập tên loại độc giả.");
                name.Focus();
                return;
            }
            try
            {
                db.Save("MemberTypes", columns, new Dictionary<string, object?>
                {
                    ["TypeName"] = name.Text.Trim(),
                    ["MaxActiveLoans"] = (int)maxLoans.Value,
                    ["LoanPeriodDays"] = (int)loanDays.Value,
                    ["MaxRenewals"] = (int)maxRenewals.Value,
                    ["IsActive"] = active.Checked
                }, original);
                dialog.DialogResult = DialogResult.OK;
            }
            catch (SqlException e) when (e.Number is 2601 or 2627)
            {
                MessageBox.Show(dialog, "Tên loại độc giả đã tồn tại. Hãy nhập tên khác.");
                name.Focus();
            }
            catch (Exception e)
            {
                MessageBox.Show(dialog, e.Message, "Không thể lưu loại độc giả");
            }
        };
        return dialog.ShowDialog(owner) == DialogResult.OK ? name.Text.Trim() : null;
    }

    (ComboBox Picker, Control Field) MemberTypeField(Form owner, DataRow? member)
    {
        int? existingId = member?.Field<int>("MemberTypeId");
        DataTable LoadTypes() => db.Query("""
            SELECT MemberTypeId,
                   TypeName + CASE WHEN IsActive = 0 THEN N' (ngừng hoạt động)' ELSE N'' END AS TypeName,
                   TypeName AS SavedName
            FROM dbo.MemberTypes
            WHERE IsActive = 1 OR MemberTypeId = @existingId
            ORDER BY TypeName
            """, new SqlParameter("@existingId", SqlDbType.Int) { Value = (object?)existingId ?? DBNull.Value });
        var types = LoadTypes();
        var picker = Lookup(types, "MemberTypeId");
        picker.BindingContext = new BindingContext();
        if (existingId.HasValue) picker.SelectedValue = existingId.Value;

        var add = ModernTheme.SecondaryButton("+ Thêm loại…", 104);
        add.Dock = DockStyle.Right;
        add.Height = 28;
        add.MinimumSize = new Size(104, 28);
        add.Margin = new Padding(8, 0, 0, 0);

        var field = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = ModernTheme.Surface };
        picker.Dock = DockStyle.Fill;
        var spacer = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = ModernTheme.Surface };
        field.Controls.Add(picker);
        field.Controls.Add(spacer);
        field.Controls.Add(add);

        add.Click += (_, _) =>
        {
            try
            {
                var savedName = EditMemberType(owner, db.Columns("MemberTypes"), null);
                if (savedName == null) return;
                var previous = picker.SelectedValue;
                types = LoadTypes();
                using var refreshed = Lookup(types, "MemberTypeId");
                picker.DataSource = refreshed.DataSource;
                var saved = types.Rows.Cast<DataRow>().FirstOrDefault(r => r.Field<string>("SavedName") == savedName);
                picker.SelectedValue = saved?["MemberTypeId"] ?? previous ?? DBNull.Value;
            }
            catch (Exception e)
            {
                MessageBox.Show(owner, e.Message, "Không thể tải loại độc giả");
            }
        };
        return (picker, field);
    }
}
