using System.Data;
using Microsoft.Data.SqlClient;

namespace SLib.DesktopApp;

public sealed partial class DatabaseView : UserControl
{
    readonly SqlLibrary db;
    readonly string table;
    readonly bool returns;
    readonly bool readOnlyMode;
    readonly DataGridView grid = new();
    readonly TextBox search = new();
    readonly ToolStripStatusLabel count = new();
    DataTable schema = new();

    Button? editBtn;
    Button? deleteBtn;
    Button? deactivateBtn;
    Button? activateBtn;
    Button? assignLocBtn;
    Button? returnActionBtn;
    Button? renewCardBtn;
    Button? memberHistoryBtn;

    static readonly Dictionary<string, string> labels = new()
    {
        ["PublisherName"] = "Nhà xuất bản",
        ["Address"] = "Địa chỉ",
        ["Phone"] = "Điện thoại",
        ["Email"] = "Email",
        ["Website"] = "Website",
        ["IsActive"] = "Hoạt động",
        ["CreatedAt"] = "Ngày tạo",
        ["AuthorName"] = "Tên tác giả",
        ["Biography"] = "Tiểu sử",
        ["BirthDate"] = "Ngày sinh",
        ["DeathDate"] = "Ngày mất",
        ["CategoryName"] = "Tên thể loại",
        ["Description"] = "Mô tả",
        ["LanguageCode"] = "Mã ngôn ngữ",
        ["LanguageName"] = "Ngôn ngữ",
        ["Title"] = "Tên sách",
        ["Subtitle"] = "Phụ đề",
        ["PublicationYear"] = "Năm xuất bản",
        ["Edition"] = "Lần xuất bản",
        ["PageCount"] = "Số trang",
        ["CoverImagePath"] = "Ảnh bìa",
        ["UpdatedAt"] = "Cập nhật",
        ["LocationCode"] = "Mã vị trí",
        ["LocationName"] = "Tên vị trí",
        ["Floor"] = "Tầng",
        ["Room"] = "Phòng",
        ["Shelf"] = "Kệ",
        ["Barcode"] = "Mã vạch",
        ["AcquisitionDate"] = "Ngày nhập",
        ["AcquisitionPrice"] = "Giá nhập",
        ["CopyCondition"] = "Tình trạng",
        ["CopyStatus"] = "Trạng thái bản sách",
        ["Notes"] = "Ghi chú",
        ["TypeName"] = "Loại độc giả",
        ["MaxActiveLoans"] = "Số bản mượn tối đa",
        ["LoanPeriodDays"] = "Số ngày mượn",
        ["MaxRenewals"] = "Số lần gia hạn tối đa",
        ["MemberCode"] = "Mã thẻ",
        ["FullName"] = "Họ tên",
        ["DateOfBirth"] = "Ngày sinh",
        ["Gender"] = "Giới tính",
        ["Organization"] = "Đơn vị",
        ["RegisteredAt"] = "Ngày đăng ký",
        ["ExpiredAt"] = "Ngày hết hạn",
        ["MemberStatus"] = "Trạng thái thẻ",
        ["LoanCode"] = "Mã phiếu",
        ["BorrowedAt"] = "Ngày mượn",
        ["LoanStatus"] = "Trạng thái phiếu",
        ["DueAt"] = "Hạn trả",
        ["ReturnedAt"] = "Ngày trả",
        ["ItemStatus"] = "Trạng thái mượn",
        ["ReturnCondition"] = "Tình trạng khi trả",
        ["AuthorOrder"] = "Thứ tự tác giả",
        ["Contribution"] = "Vai trò",
        ["IsPrimary"] = "Thể loại chính",
        ["BookId"] = "Mã sách",
        ["PublisherId"] = "Mã NXB",
        ["LanguageId"] = "Mã ngôn ngữ",
        ["AuthorId"] = "Mã tác giả",
        ["CategoryId"] = "Mã thể loại",
        ["ParentCategoryId"] = "Thể loại cha",
        ["LocationId"] = "Mã vị trí",
        ["BookCopyId"] = "Mã bản sách",
        ["MemberId"] = "Mã độc giả",
        ["LoanId"] = "ID phiếu",
        ["LoanItemId"] = "Mã dòng mượn",
        ["EmployeeId"] = "Nhân viên"
    };

    static readonly Dictionary<string, string> subtitles = new()
    {
        ["Books"] = "Biên mục đầu sách, mã ISBN, nhà xuất bản, ngôn ngữ và trạng thái lưu hành",
        ["BookCopies"] = "Theo dõi từng bản sách vật lý theo mã vạch, kệ lưu trữ và tình trạng",
        ["Members"] = "Quản lý hồ sơ thẻ độc giả, hạn thẻ và phân loại chính sách mượn",
        ["MemberTypes"] = "Thiết lập hạn mức mượn tối đa, thời hạn mượn và số lần gia hạn",
        ["Loans"] = "Lập phiếu mượn mới và theo dõi trạng thái phiếu đang lưu hành",
        ["LoanItems"] = "Ghi nhận nhận trả sách, đánh giá tình trạng vật lý và lưu lịch sử",
        ["Publishers"] = "Danh mục nhà xuất bản liên kết với đầu sách",
        ["Authors"] = "Danh mục tác giả kèm tiểu sử và mốc thời gian",
        ["Categories"] = "Phân loại chủ đề sách theo cấu trúc cha – con",
        ["Languages"] = "Danh mục ngôn ngữ xuất bản của tài liệu",
        ["Locations"] = "Vị trí tầng, phòng và kệ lưu trữ bản sách trong kho",
        ["BookAuthors"] = "Liên kết giữa đầu sách và tác giả theo thứ tự đóng góp",
        ["BookCategories"] = "Liên kết phân loại thể loại cho từng đầu sách"
    };

    string Label(string s) => AppStrings.ColumnLabel(table, s);

    public DatabaseView(SqlLibrary db, string title, bool readOnly = false, bool returns = false)
    {
        if (db.IsReader) { readOnly = true; returns = false; }
        this.db = db;
        this.returns = returns;
        readOnlyMode = readOnly;
        table = returns ? "LoanItems" : SqlLibrary.Tables[title];
        Text = returns ? AppStrings.T("Trả sách / Chi tiết mượn", "Return / Loan Items") : AppStrings.ScreenTitle(title);
        Width = 1150;
        Height = 680;
        Font = ModernTheme.BodyFont;
        BackColor = ModernTheme.Canvas;
        ForeColor = ModernTheme.TextPrimary;

        string subtitle = AppStrings.TableSubtitle(table, readOnly);

        Button? headerPrimary = null;
        if (!readOnly && !returns && table != "LoanItems")
        {
            headerPrimary = ModernTheme.PrimaryButton(
                table == "Loans" ? AppStrings.T("+ Lập phiếu mượn", "+ New Loan") : AppStrings.T("+ Thêm mới", "+ Add New"),
                116);
            headerPrimary.Click += (_, _) => Run(() =>
            {
                if (table == "Loans") Borrow();
                else Edit(null);
            });
        }

        var header = ModernTheme.CreatePageHeader(Text, subtitle, headerPrimary);

        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = ModernTheme.Canvas,
            Padding = new Padding(20, 8, 20, 8),
            Margin = Padding.Empty
        };
        bar.Controls.Add(ModernTheme.CreateSearchBox(search, AppStrings.T($"Tìm kiếm trong {Text.ToLowerInvariant()}...", $"Search {Text.ToLowerInvariant()}...")));

        Button AddButton(Button button, Action action, bool initiallyVisible = true)
        {
            button.Visible = initiallyVisible;
            button.Click += (_, _) => Run(action);
            bar.Controls.Add(button);
            return button;
        }

        if (!readOnly && !returns)
        {
            if (table is not "Loans" and not "LoanItems")
            {
                editBtn = AddButton(ModernTheme.PrimaryButton(AppStrings.T("Sửa", "Edit"), 74), () => Edit(Current()), initiallyVisible: false);
                deleteBtn = AddButton(ModernTheme.DangerButton(AppStrings.T("Xóa", "Delete"), 74), DeleteSelected, initiallyVisible: false);
            }
        }
        if (!readOnly && !returns && SqlLibrary.SupportsActive(table))
        {
            deactivateBtn = AddButton(ModernTheme.DangerButton(AppStrings.T("Ngừng hoạt động", "Deactivate"), 116), () => SetSelectedActive(false), initiallyVisible: false);
            activateBtn = AddButton(ModernTheme.SecondaryButton(AppStrings.T("Kích hoạt", "Activate"), 90), () => SetSelectedActive(true), initiallyVisible: false);
        }
        if (!readOnly && !returns && table == "BookCopies")
        {
            assignLocBtn = AddButton(ModernTheme.SecondaryButton(AppStrings.T("Chuyển / Gán vị trí kệ", "Assign Shelf"), 148), AssignLocationSelected, initiallyVisible: false);
        }
        if (!readOnly && !returns && table == "Members")
        {
            renewCardBtn = AddButton(ModernTheme.SecondaryButton(AppStrings.T("Gia hạn thẻ (+1 năm)", "Renew Card (+1 yr)"), 146), RenewSelectedMemberCard, initiallyVisible: false);
            memberHistoryBtn = AddButton(ModernTheme.SecondaryButton(AppStrings.T("Lịch sử mượn & phạt", "Loan & Fine History"), 148), ShowSelectedMemberHistory, initiallyVisible: false);
        }
        if (returns)
            returnActionBtn = AddButton(ModernTheme.PrimaryButton(AppStrings.T("Nhận trả sách", "Return Book"), 120), ReturnBook, initiallyVisible: false);

        if (!readOnly && !returns && (SqlLibrary.SupportsActive(table) || table == "BookCopies"))
            AddButton(ModernTheme.SecondaryButton(AppStrings.T("Chọn tất cả", "Select All"), 96), () => grid.SelectAll());

        AddButton(ModernTheme.SecondaryButton(AppStrings.T("Làm mới", "Refresh"), 84), LoadRows);
        AddButton(ModernTheme.SecondaryButton(AppStrings.T("Xuất CSV", "Export CSV"), 86), Export);

        ModernTheme.StyleGrid(grid, fillColumns: true);
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.MultiSelect = true;
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && e.ColumnIndex < grid.Columns.Count)
                ModernTheme.ApplyStatusFormatting(e, grid.Columns[e.ColumnIndex].Name);
        };
        grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (!readOnlyMode && !returns && table is not "Loans" and not "LoanItems")
                Run(() => Edit(Current()));
            else if (returns)
                Run(ReturnBook);
        };

        var gridHost = new Panel { Dock = DockStyle.Fill, BackColor = ModernTheme.Canvas, Padding = new Padding(24, 0, 24, 14) };
        var card = ModernTheme.CreateCard(new Padding(1));
        card.Dock = DockStyle.Fill;
        card.Controls.Add(grid);
        gridHost.Controls.Add(card);

        var status = new StatusStrip
        {
            Renderer = new ModernTheme.FlatToolStripRenderer(),
            BackColor = ModernTheme.Surface,
            ForeColor = ModernTheme.TextMuted,
            Font = ModernTheme.SmallFont,
            Padding = new Padding(20, 3, 20, 3)
        };
        count.ForeColor = ModernTheme.TextMuted;
        status.Items.Add(count);

        Controls.Add(gridHost);
        Controls.Add(bar);
        Controls.Add(header);
        Controls.Add(status);

        grid.SelectionChanged += (_, _) => UpdateCount();
        grid.DataBindingComplete += (_, _) => { grid.ClearSelection(); UpdateCount(); };
        search.TextChanged += (_, _) => Filter();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (grid.DataSource == null) Run(LoadRows);
    }

    void Run(Action a)
    {
        try
        {
            UseWaitCursor = true;
            a();
        }
        catch (SqlException e)
        {
            MessageBox.Show(this,
                e.Number == 547 ? "Dữ liệu đang được tham chiếu hoặc không thỏa điều kiện. Kiểm tra bản sách/phiếu trước khi sửa hoặc xóa."
                : e.Number is 2601 or 2627 ? "Mã hoặc thông tin duy nhất đã tồn tại."
                : "SQL Server: " + e.Message,
                "Không thể thực hiện", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception e)
        {
            MessageBox.Show(this, e.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    DataRow Current()
    {
        if (grid.SelectedRows.Count != 1) throw new Exception("Chọn đúng một hàng để sửa, xóa hoặc trả sách.");
        return (grid.SelectedRows[0].DataBoundItem as DataRowView)?.Row ?? throw new Exception("Chọn một bản ghi.");
    }

    void DeleteSelected()
    {
        var row = Current();
        if (table == "BookCopies" && row["CopyStatus"].ToString() is "OnLoan" or "Reserved")
            throw new Exception($"Không thể xóa bản sách đang ở trạng thái {row["CopyStatus"]} (đang cho mượn hoặc đang tạm giữ trong hàng chờ).");
        string prompt = table == "MemberTypes" ? $"Xóa loại độc giả “{row["TypeName"]}”?" : "Xóa bản ghi đã chọn?";
        if (MessageBox.Show(this, prompt, "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            db.Delete(table, schema, row);
            LoadRows();
        }
        catch (SqlException e) when (table == "MemberTypes" && e.Number == 547)
        {
            MessageBox.Show(this, "Loại này đang được dùng trong hồ sơ độc giả. Hãy chọn Ngừng hoạt động nếu muốn ngừng sử dụng loại này.", "Không thể xóa");
        }
    }

    void AssignLocationSelected()
    {
        var selected = grid.SelectedRows.Cast<DataGridViewRow>()
            .Select(r => (r.DataBoundItem as DataRowView)?.Row)
            .Where(r => r != null).Cast<DataRow>().ToArray();
        if (selected.Length == 0)
            throw new Exception("Chọn một hoặc nhiều bản sách cần chuyển / gán vị trí kệ (dùng Ctrl/Shift hoặc Chọn tất cả).");

        using var dialog = ModernTheme.CreateDialog($"Chuyển / Gán vị trí kệ ({selected.Length} bản sách)", 540, 250);
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(22, 16, 22, 10),
            BackColor = ModernTheme.Canvas
        };

        body.Controls.Add(new Label
        {
            Text = $"Áp dụng vị trí lưu trữ mới cho {selected.Length} bản sách đã chọn (thực hiện đồng bộ trong 1 giao dịch).",
            AutoSize = true,
            MaximumSize = new Size(480, 0),
            ForeColor = ModernTheme.TextPrimary,
            Margin = new Padding(0, 0, 0, 8)
        });

        var picker = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, DisplayMember = "Text", ValueMember = "Id" };
        ModernTheme.StyleInput(picker);

        void LoadLocationOptions(int? selectId)
        {
            var locs = db.ListActiveLocations();
            var items = new[] { new { Id = (object)DBNull.Value, Text = "— Bỏ gán vị trí (chưa xếp kệ) —" } }
                .Concat(locs.Rows.Cast<DataRow>().Select(r => new
                {
                    Id = (object)r.Field<int>("LocationId"),
                    Text = r.Field<string>("DisplayText") ?? r.Field<string>("LocationName")!
                }))
                .ToList();
            picker.BindingContext = new BindingContext();
            picker.DataSource = items;
            if (selectId.HasValue && items.Any(x => x.Id is int id && id == selectId.Value))
                picker.SelectedValue = selectId.Value;
            else
                picker.SelectedValue = DBNull.Value;
        }
        LoadLocationOptions(null);

        var addBtn = ModernTheme.SecondaryButton("+ Thêm kệ…", 100);
        addBtn.Dock = DockStyle.Right;
        addBtn.Height = 28;
        addBtn.MinimumSize = new Size(100, 28);
        addBtn.Margin = Padding.Empty;
        addBtn.Click += (_, _) =>
        {
            using var qd = ModernTheme.CreateDialog("Thêm nhanh vị trí kệ", 460, 360);
            var qb = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(20, 14, 20, 10), BackColor = ModernTheme.Canvas };
            var code = new TextBox { Dock = DockStyle.Top, PlaceholderText = "VD: K-VH01" };
            var name = new TextBox { Dock = DockStyle.Top, PlaceholderText = "VD: Kệ Văn học Việt Nam" };
            var floor = new TextBox { Dock = DockStyle.Top, PlaceholderText = "VD: 2" };
            var room = new TextBox { Dock = DockStyle.Top, PlaceholderText = "VD: Phòng Đọc A" };
            var shelf = new TextBox { Dock = DockStyle.Top, PlaceholderText = "VD: A3" };
            foreach (var tb in new[] { code, name, floor, room, shelf }) ModernTheme.StyleInput(tb);

            var r3 = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 3, Height = 62, BackColor = ModernTheme.Canvas };
            r3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            r3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
            r3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            static Panel Mini(string l, Control c) { var p = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 8, 0), BackColor = ModernTheme.Canvas }; var lb = ModernTheme.FieldLabel(l); lb.Dock = DockStyle.Top; p.Controls.Add(c); p.Controls.Add(lb); return p; }
            r3.Controls.Add(Mini("Tầng", floor), 0, 0);
            r3.Controls.Add(Mini("Phòng", room), 1, 0);
            r3.Controls.Add(Mini("Kệ", shelf), 2, 0);

            qb.Controls.Add(ModernTheme.FieldLabel("Mã vị trí", true));
            qb.Controls.Add(code);
            qb.Controls.Add(ModernTheme.FieldLabel("Tên vị trí", true));
            qb.Controls.Add(name);
            qb.Controls.Add(r3);

            int? newId = null;
            var qCancel = ModernTheme.SecondaryButton("Hủy"); qCancel.DialogResult = DialogResult.Cancel;
            var qSave = ModernTheme.PrimaryButton("Lưu vị trí", 108);
            qSave.Click += (_, _) => Run(() =>
            {
                newId = db.CreateQuickLocation(code.Text, name.Text, floor.Text, room.Text, shelf.Text);
                qd.DialogResult = DialogResult.OK;
            });
            qd.Controls.Add(qb);
            qd.Controls.Add(ModernTheme.CreateDialogFooter(qSave, qCancel));
            qd.AcceptButton = qSave;
            qd.CancelButton = qCancel;
            if (qd.ShowDialog(dialog) == DialogResult.OK && newId.HasValue) LoadLocationOptions(newId.Value);
        };

        var row = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = ModernTheme.Canvas };
        var gap = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = ModernTheme.Canvas };
        row.Controls.AddRange([picker, gap, addBtn]);

        body.Controls.Add(ModernTheme.FieldLabel("Chọn vị trí kệ đích", true));
        body.Controls.Add(row);

        var cancel = ModernTheme.SecondaryButton("Hủy");
        cancel.DialogResult = DialogResult.Cancel;
        var apply = ModernTheme.PrimaryButton($"Áp dụng ({selected.Length} bản)", 148);
        apply.Click += (_, _) => Run(() =>
        {
            int? locId = picker.SelectedValue is int id ? id : null;
            int changed = db.BulkAssignLocation(selected.Select(r => Convert.ToInt32(r["BookCopyId"])), locId);
            dialog.DialogResult = DialogResult.OK;
            LoadRows();
            MessageBox.Show(this, $"Đã cập nhật vị trí kệ cho {changed} bản sách.", "Chuyển vị trí kệ thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        });

        dialog.Controls.Add(body);
        dialog.Controls.Add(ModernTheme.CreateDialogFooter(apply, cancel));
        dialog.AcceptButton = apply;
        dialog.CancelButton = cancel;
        dialog.ShowDialog(this);
    }

    void RenewSelectedMemberCard()
    {
        var row = Current();
        int memberId = Convert.ToInt32(row["MemberId"]);
        string name = row["FullName"].ToString()!;
        if (MessageBox.Show(this,
            AppStrings.T($"Gia hạn thẻ thêm 1 năm cho độc giả “{name}”?", $"Extend library card by 1 year for “{name}”?"),
            AppStrings.T("Xác nhận gia hạn thẻ", "Confirm Card Renewal"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        DateTime newExp = db.RenewMemberCard(memberId, 1);
        LoadRows();
        MessageBox.Show(this,
            AppStrings.T($"Đã gia hạn thẻ cho “{name}” đến ngày {newExp:dd/MM/yyyy}.", $"Extended card for “{name}” until {newExp:dd/MM/yyyy}."),
            AppStrings.T("Gia hạn thành công", "Card Renewed"), MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    void ShowSelectedMemberHistory()
    {
        var row = Current();
        int memberId = Convert.ToInt32(row["MemberId"]);
        string name = row["FullName"].ToString()!;
        string code = row["MemberCode"].ToString()!;
        var (loans, fines) = db.GetMemberActivityHistory(memberId);

        using var d = ModernTheme.CreateDialog(AppStrings.T($"Lịch sử hoạt động — {name} ({code})", $"Activity History — {name} ({code})"), 860, 540);
        var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 8), BackColor = ModernTheme.Canvas };
        var tabs = new TabControl { Dock = DockStyle.Fill, Font = ModernTheme.BodyFont };

        var loanTab = new TabPage(AppStrings.T($"Lịch sử mượn trả ({loans.Rows.Count})", $"Borrowing History ({loans.Rows.Count})")) { BackColor = ModernTheme.Surface, Padding = new Padding(4) };
        var loanGrid = new DataGridView { DataSource = loans, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, MultiSelect = false };
        ModernTheme.StyleGrid(loanGrid, fillColumns: true);
        loanGrid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && e.ColumnIndex < loanGrid.Columns.Count)
                ModernTheme.ApplyStatusFormatting(e, loanGrid.Columns[e.ColumnIndex].Name);
        };
        loanTab.Controls.Add(loanGrid);

        var fineTab = new TabPage(AppStrings.T($"Lịch sử phạt & đền bù ({fines.Rows.Count})", $"Fines History ({fines.Rows.Count})")) { BackColor = ModernTheme.Surface, Padding = new Padding(4) };
        var fineGrid = new DataGridView { DataSource = fines, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, MultiSelect = false };
        ModernTheme.StyleGrid(fineGrid, fillColumns: true);
        fineGrid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && e.ColumnIndex < fineGrid.Columns.Count)
                ModernTheme.ApplyStatusFormatting(e, fineGrid.Columns[e.ColumnIndex].Name);
        };
        fineTab.Controls.Add(fineGrid);

        tabs.TabPages.AddRange([loanTab, fineTab]);
        host.Controls.Add(tabs);

        var closeBtn = ModernTheme.PrimaryButton(AppStrings.T("Đóng", "Close"), 92);
        closeBtn.DialogResult = DialogResult.OK;
        d.Controls.Add(host);
        d.Controls.Add(ModernTheme.CreateDialogFooter(closeBtn));
        d.AcceptButton = closeBtn;
        d.CancelButton = closeBtn;
        d.ShowDialog(this);
    }

    void SetSelectedActive(bool active)
    {
        var selected = grid.SelectedRows.Cast<DataGridViewRow>()
            .Select(r => (r.DataBoundItem as DataRowView)?.Row)
            .Where(r => r != null).Cast<DataRow>().ToArray();
        if (selected.Length == 0) throw new Exception("Chọn các hàng cần đổi trạng thái. Dùng Ctrl/Shift hoặc Ctrl+A.");
        var key = schema.Rows.Cast<DataRow>().Single(r => Convert.ToInt32(r["IsKey"]) == 1)["COLUMN_NAME"].ToString()!;
        var action = active ? "Kích hoạt" : "Ngừng hoạt động";
        if (MessageBox.Show(this, $"{action} {selected.Length} bản ghi đã chọn?", "Xác nhận đổi trạng thái", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        int changed = db.SetActive(table, selected.Select(r => Convert.ToInt32(r[key])), active);
        LoadRows();
        MessageBox.Show(this, $"Đã cập nhật {changed} bản ghi.", action);
    }

    void UpdateCount()
    {
        if (grid.DataSource is DataTable t)
            count.Text = $"{t.DefaultView.Count} / {t.Rows.Count} bản ghi  ·  Đã chọn {grid.SelectedRows.Count}  ·  Chọn dòng để hiện thao tác · Nhấp đúp để sửa";
        UpdateActionVisibility();
    }

    void UpdateActionVisibility()
    {
        var selectedRows = grid.SelectedRows.Cast<DataGridViewRow>()
            .Select(r => (r.DataBoundItem as DataRowView)?.Row)
            .Where(r => r != null).Cast<DataRow>().ToArray();
        int n = selectedRows.Length;

        if (editBtn != null) editBtn.Visible = n == 1;
        if (deleteBtn != null) deleteBtn.Visible = n == 1;

        if (deactivateBtn != null && activateBtn != null && grid.DataSource is DataTable dt && dt.Columns.Contains("IsActive"))
        {
            deactivateBtn.Visible = n > 0 && selectedRows.Any(r => r["IsActive"] != DBNull.Value && Convert.ToBoolean(r["IsActive"]));
            activateBtn.Visible = n > 0 && selectedRows.Any(r => r["IsActive"] != DBNull.Value && !Convert.ToBoolean(r["IsActive"]));
        }

        if (assignLocBtn != null)
        {
            assignLocBtn.Visible = n > 0;
            if (n > 0) assignLocBtn.Text = n > 1 ? AppStrings.T($"Chuyển / Gán kệ ({n})", $"Assign Shelf ({n})") : AppStrings.T("Chuyển / Gán vị trí kệ", "Assign Shelf");
        }

        if (renewCardBtn != null)
            renewCardBtn.Visible = n == 1 && selectedRows[0]["MemberStatus"].ToString() != "Closed";

        if (memberHistoryBtn != null)
            memberHistoryBtn.Visible = n == 1;

        if (returnActionBtn != null)
        {
            returnActionBtn.Visible = n == 1
                && selectedRows[0].Table.Columns.Contains("ItemStatus")
                && selectedRows[0]["ItemStatus"].ToString() == "Borrowed"
                && selectedRows[0]["ReturnedAt"] == DBNull.Value;
        }
    }

    void LoadRows()
    {
        schema = db.IsReader ? new DataTable() : db.Columns(table);
        grid.DataSource = db.ListForDisplay(table);
        var hiddenFkCols = table switch
        {
            "BookAuthors" => new HashSet<string> { "BookId", "AuthorId" },
            "BookCategories" => new HashSet<string> { "BookId", "CategoryId" },
            "BookCopies" => new HashSet<string> { "BookId", "LocationId" },
            "Books" => new HashSet<string> { "PublisherId", "LanguageId" },
            "Members" => new HashSet<string> { "MemberTypeId" },
            "Categories" => new HashSet<string> { "ParentCategoryId" },
            "LoanItems" => new HashSet<string> { "LoanId", "BookCopyId" },
            _ => new HashSet<string>()
        };

        foreach (DataGridViewColumn c in grid.Columns)
        {
            c.Visible = !hiddenFkCols.Contains(c.Name);
            c.HeaderText = Label(c.Name);
            c.MinimumWidth = 28;
            if (c is DataGridViewCheckBoxColumn)
            {
                c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
            c.FillWeight = c.Name switch
            {
                "Title" or "DisplayBookTitle" or "FullName" or "DisplayMemberName" or "PublisherName" or "DisplayPublisherName" => 150,
                "DisplayAuthorName" or "DisplayCategoryName" or "DisplayLocation" => 140,
                "Subtitle" or "Description" or "Biography" or "Address" or "Notes" => 130,
                "ISBN" or "Email" or "Website" or "CoverImagePath" or "Barcode" or "DisplayBarcode" or "LoanCode" or "DisplayLoanCode" => 110,
                "BookId" or "PublisherId" or "LanguageId" or "AuthorId" or "CategoryId" or "MemberId" or "LoanId" or "LoanItemId" or "BookCopyId" or "LocationId" or "MemberTypeId" => 55,
                "IsActive" or "PublicationYear" or "PageCount" or "AuthorOrder" or "Floor" or "Room" or "Shelf" => 65,
                _ => 95
            };
        }
        grid.ClearSelection();
        Filter();
    }

    void Filter()
    {
        if (grid.DataSource is not DataTable t) return;
        string q = search.Text.Trim();
        var escaped = q.Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
        t.DefaultView.RowFilter = q == "" ? "" : string.Join(" OR ", t.Columns.Cast<DataColumn>().Select(c => $"CONVERT([{c.ColumnName}], 'System.String') LIKE '%{escaped}%'"));
        UpdateCount();
    }

    void Export()
    {
        using var f = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = table + ".csv" };
        if (f.ShowDialog(this) != DialogResult.OK) return;
        var t = (DataTable)grid.DataSource!;
        var visibleCols = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToArray();
        string Q(object? v) => "\"" + (v?.ToString() ?? "").Replace("\"", "\"\"") + "\"";
        File.WriteAllLines(f.FileName,
            new[] { string.Join(",", visibleCols.Select(c => Q(c.HeaderText))) }
                .Concat(t.DefaultView.Cast<DataRowView>().Select(r => string.Join(",", visibleCols.Select(c => Q(r.Row[c.DataPropertyName]))))),
            new System.Text.UTF8Encoding(true));
    }

    public static ComboBox Lookup(DataTable source, string key)
    {
        var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, DisplayMember = "Text", ValueMember = "Key", BindingContext = new BindingContext() };
        ModernTheme.StyleInput(c);
        var name = source.Columns.Cast<DataColumn>().Select(x => x.ColumnName)
            .FirstOrDefault(x => x is "Title" or "FullName" or "PublisherName" or "AuthorName" or "CategoryName" or "LanguageName" or "LocationName" or "TypeName" or "Barcode" or "LoanCode");
        c.DataSource = new[] { new { Key = (object)DBNull.Value, Text = "— Chọn —" } }
            .Concat(source.Rows.Cast<DataRow>().Select(r => new { Key = r[key], Text = r[key] + " — " + (name == null ? "" : r[name].ToString()) })).ToList();
        return c;
    }

    static readonly Dictionary<string, string[]> options = new()
    {
        ["CopyCondition"] = ["New", "Good", "Fair", "Damaged"],
        ["CopyStatus"] = ["Available", "Reserved", "Lost", "Withdrawn"],
        ["Gender"] = ["Male", "Female", "Other"],
        ["MemberStatus"] = ["Active", "Suspended", "Expired", "Closed"]
    };

    void Edit(DataRow? original)
    {
        if (table == "MemberTypes")
        {
            if (EditMemberType(this, schema, original) != null) LoadRows();
            return;
        }

        bool useGroupedTabs = table is "Books" or "Members";
        using var dialog = ModernTheme.CreateDialog((original == null ? "Thêm mới " : "Chỉnh sửa ") + Text, useGroupedTabs ? 880 : 660, useGroupedTabs ? 620 : 620);

        var inputs = new Dictionary<string, (DataRow Meta, Control Input)>();
        var foreign = db.ForeignKeys(table);
        var previousAuthors = new HashSet<int>();
        var authorIds = new List<int>();
        CheckedListBox? authorPicker = null;
        var previousCategories = new HashSet<int>();
        var categoryIds = new List<int>();
        CheckedListBox? categoryPicker = null;

        Control BuildInput(DataRow meta, out Control displayControl)
        {
            string col = meta["COLUMN_NAME"].ToString()!, type = meta["DATA_TYPE"].ToString()!;
            Control input;
            var fk = foreign.Rows.Cast<DataRow>().FirstOrDefault(r => r["Col"].ToString() == col);
            if (table == "Members" && col == "MemberTypeId")
            {
                var (picker, field) = MemberTypeField(dialog, original);
                displayControl = field;
                return picker;
            }
            if (fk != null)
            {
                var combo = Lookup(db.List(fk["RefTable"].ToString()!), fk["RefCol"].ToString()!);
                if (original != null) combo.SelectedValue = original[col];
                input = combo;
            }
            else if (options.TryGetValue(col, out var choices))
            {
                var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, DisplayMember = "Text", ValueMember = "Key", BindingContext = new BindingContext() };
                ModernTheme.StyleInput(c);
                var items = new[] { new { Key = (object)DBNull.Value, Text = AppStrings.T("— Chọn —", "— Select —") } }
                    .Concat(choices.Select(ch => new { Key = (object)ch, Text = AppStrings.EnumLabel(col, ch) }))
                    .ToList();
                c.DataSource = items;
                string selected = original?[col].ToString() ?? (col == "CopyStatus" ? "Available" : col == "CopyCondition" ? "Good" : col == "MemberStatus" ? "Active" : "");
                c.SelectedValue = string.IsNullOrEmpty(selected) ? (object)DBNull.Value : selected;
                input = c;
            }
            else if (type == "bit")
            {
                input = new CheckBox
                {
                    Text = "Đang hoạt động",
                    Checked = original == null || original[col] != DBNull.Value && Convert.ToBoolean(original[col]),
                    AutoSize = true,
                    Margin = new Padding(0, 6, 0, 4)
                };
            }
            else if (type is "date" or "datetime2" or "datetime")
            {
                input = new DateTimePicker
                {
                    Format = DateTimePickerFormat.Custom,
                    CustomFormat = "dd/MM/yyyy",
                    ShowCheckBox = true,
                    Checked = original != null && original[col] != DBNull.Value,
                    Value = original != null && original[col] != DBNull.Value ? Convert.ToDateTime(original[col]) : DateTime.Today,
                    Dock = DockStyle.Top,
                    Font = ModernTheme.BodyFont
                };
            }
            else
            {
                bool multiline = col is "Description" or "Biography" or "Notes" or "Address";
                var tb = new TextBox
                {
                    Text = original?[col].ToString() ?? (col == "MaxActiveLoans" ? "3" : col == "LoanPeriodDays" ? "14" : col == "MaxRenewals" ? "0" : col == "AuthorOrder" ? "1" : (table == "BookCopies" && col == "Barcode" ? "SL-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant() : "")),
                    Dock = DockStyle.Top,
                    Multiline = multiline,
                    Height = multiline ? 90 : 28,
                    ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None
                };
                ModernTheme.StyleInput(tb);
                input = tb;
            }

            if (table == "BookCopies" && original != null && original["CopyStatus"].ToString() is "OnLoan" or "Reserved" && (col is "BookId" or "CopyStatus" or "CopyCondition"))
                input.Enabled = false;

            displayControl = input;
            return input;
        }

        var fieldWidgets = new Dictionary<string, (DataRow Meta, Control Input, Control Display)>();
        foreach (DataRow meta in schema.Rows)
        {
            string col = meta["COLUMN_NAME"].ToString()!;
            bool key = Convert.ToInt32(meta["IsKey"]) == 1;
            if (Convert.ToInt32(meta["IsIdentity"]) == 1 || col is "CreatedAt" or "UpdatedAt" or "RegisteredAt" || original != null && key)
                continue;
            var input = BuildInput(meta, out var display);
            inputs[col] = (meta, input);
            fieldWidgets[col] = (meta, input, display);
        }

        if (table == "Books")
        {
            if (original != null)
            {
                previousAuthors = db.Query("SELECT AuthorId FROM dbo.BookAuthors WHERE BookId=@book",
                    new SqlParameter("@book", original.Field<int>("BookId")))
                    .Rows.Cast<DataRow>().Select(row => row.Field<int>("AuthorId")).ToHashSet();
            }
            authorPicker = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, MinimumSize = new Size(0, 140) };
            ModernTheme.StyleInput(authorPicker);
            var authors = db.Query("SELECT AuthorId, AuthorName, IsActive FROM dbo.Authors ORDER BY AuthorName, AuthorId");
            foreach (DataRow author in authors.Rows)
            {
                int authorId = author.Field<int>("AuthorId");
                bool isSelected = previousAuthors.Contains(authorId);
                bool isActive = author.Field<bool>("IsActive");
                if (!isActive && !isSelected) continue;
                authorIds.Add(authorId);
                authorPicker.Items.Add(author.Field<string>("AuthorName") + (isActive ? "" : " (ngừng hoạt động)"), isSelected);
            }
            if (authorIds.Count == 0) { authorPicker.Dispose(); authorPicker = null; }

            if (original != null)
            {
                previousCategories = db.Query("SELECT CategoryId FROM dbo.BookCategories WHERE BookId=@book",
                    new SqlParameter("@book", original.Field<int>("BookId")))
                    .Rows.Cast<DataRow>().Select(row => row.Field<int>("CategoryId")).ToHashSet();
            }
            categoryPicker = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, MinimumSize = new Size(0, 140) };
            ModernTheme.StyleInput(categoryPicker);
            var categories = db.Query("SELECT CategoryId, CategoryName, IsActive FROM dbo.Categories ORDER BY CategoryName, CategoryId");
            foreach (DataRow cat in categories.Rows)
            {
                int catId = cat.Field<int>("CategoryId");
                bool isSelected = previousCategories.Contains(catId);
                bool isActive = cat.Field<bool>("IsActive");
                if (!isActive && !isSelected) continue;
                categoryIds.Add(catId);
                categoryPicker.Items.Add(cat.Field<string>("CategoryName") + (isActive ? "" : " (ngừng hoạt động)"), isSelected);
            }
            if (categoryIds.Count == 0) { categoryPicker.Dispose(); categoryPicker = null; }
        }

        static Control WrapField(string label, bool required, Control control)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 14, 10),
                BackColor = ModernTheme.Surface
            };
            var lbl = ModernTheme.FieldLabel(label, required);
            lbl.Dock = DockStyle.Top;
            control.Dock = DockStyle.Top;
            panel.Controls.Add(control);
            panel.Controls.Add(lbl);
            return panel;
        }

        static TableLayoutPanel TwoColumnGrid()
        {
            var gridPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                GrowStyle = TableLayoutPanelGrowStyle.AddRows,
                AutoScroll = true,
                Padding = new Padding(18, 14, 10, 14),
                BackColor = ModernTheme.Surface
            };
            gridPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            gridPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            return gridPanel;
        }

        if (useGroupedTabs)
        {
            var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(20, 16, 20, 12), BackColor = ModernTheme.Canvas };
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 224));

            var tabs = new TabControl { Dock = DockStyle.Fill, Font = ModernTheme.BodyFont };

            var sideCard = ModernTheme.CreateCard(new Padding(16));
            sideCard.Dock = DockStyle.Fill;
            sideCard.Margin = new Padding(14, 24, 0, 0);

            if (table == "Books")
            {
                var tabBasic = new TabPage("Thông tin cơ bản") { BackColor = ModernTheme.Surface };
                var g1 = TwoColumnGrid();
                var basicCols = new[] { "Title", "ISBN", "Subtitle", "PublisherId", "LanguageId", "PublicationYear", "Edition", "PageCount", "CoverImagePath", "IsActive" };
                int r = 0, c = 0;
                foreach (var col in basicCols)
                {
                    if (!fieldWidgets.TryGetValue(col, out var w)) continue;
                    bool span2 = col is "Title" or "Subtitle" or "CoverImagePath";
                    if (span2 && c == 1) { r++; c = 0; }
                    var cell = WrapField(Label(col), w.Meta["IS_NULLABLE"].ToString() == "NO", w.Display);
                    g1.Controls.Add(cell, c, r);
                    if (span2) { g1.SetColumnSpan(cell, 2); r++; c = 0; }
                    else { c++; if (c == 2) { r++; c = 0; } }
                }
                tabBasic.Controls.Add(g1);

                var tabExtra = new TabPage(AppStrings.T("Tác giả, Thể loại & Mô tả", "Authors, Categories & Description")) { BackColor = ModernTheme.Surface, Padding = new Padding(18) };
                var extraLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, BackColor = ModernTheme.Surface };
                extraLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                extraLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                extraLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                extraLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 54));
                extraLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                extraLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 46));
                extraLayout.Controls.Add(ModernTheme.FieldLabel(AppStrings.T("Tác giả của đầu sách", "Book Authors")), 0, 0);
                extraLayout.Controls.Add(ModernTheme.FieldLabel(AppStrings.T("Thể loại của đầu sách", "Book Categories")), 1, 0);

                var authorControl = authorPicker ?? (Control)new Label { Text = "Thêm tác giả trong Danh mục → Tác giả.", ForeColor = ModernTheme.TextMuted, AutoSize = true };
                authorControl.Margin = new Padding(0, 0, 10, 8);
                extraLayout.Controls.Add(authorControl, 0, 1);

                var categoryControl = categoryPicker ?? (Control)new Label { Text = "Thêm thể loại trong Danh mục → Thể loại sách.", ForeColor = ModernTheme.TextMuted, AutoSize = true };
                categoryControl.Margin = new Padding(6, 0, 0, 8);
                extraLayout.Controls.Add(categoryControl, 1, 1);

                if (fieldWidgets.TryGetValue("Description", out var desc))
                {
                    var descLbl = ModernTheme.FieldLabel(AppStrings.T("Mô tả nội dung", "Description"));
                    extraLayout.Controls.Add(descLbl, 0, 2);
                    extraLayout.SetColumnSpan(descLbl, 2);
                    desc.Display.Dock = DockStyle.Fill;
                    extraLayout.Controls.Add(desc.Display, 0, 3);
                    extraLayout.SetColumnSpan(desc.Display, 2);
                }
                tabExtra.Controls.Add(extraLayout);

                tabs.TabPages.AddRange([tabBasic, tabExtra]);

                var previewTitle = new Label { Text = original?["Title"]?.ToString() ?? "Đầu sách mới", Font = ModernTheme.CardTitleFont, ForeColor = ModernTheme.TextPrimary, Dock = DockStyle.Top, AutoSize = false, Height = 44, TextAlign = ContentAlignment.MiddleCenter };
                var previewSub = new Label { Text = original?["ISBN"]?.ToString() ?? "Chưa có ISBN", Font = ModernTheme.SmallFont, ForeColor = ModernTheme.TextMuted, Dock = DockStyle.Top, Height = 24, TextAlign = ContentAlignment.MiddleCenter };
                var coverBox = new PictureBox { Dock = DockStyle.Top, Height = 230, SizeMode = PictureBoxSizeMode.Zoom, BackColor = ModernTheme.SurfaceMuted, BorderStyle = BorderStyle.FixedSingle };
                var pickCover = ModernTheme.SecondaryButton("Chọn ảnh bìa…", 160);
                pickCover.Dock = DockStyle.Top;
                pickCover.Margin = new Padding(0, 12, 0, 0);

                void RefreshCover()
                {
                    if (fieldWidgets.TryGetValue("Title", out var t)) previewTitle.Text = string.IsNullOrWhiteSpace(t.Input.Text) ? "Đầu sách mới" : t.Input.Text.Trim();
                    if (fieldWidgets.TryGetValue("ISBN", out var i)) previewSub.Text = string.IsNullOrWhiteSpace(i.Input.Text) ? "Chưa có ISBN" : "ISBN: " + i.Input.Text.Trim();
                    if (fieldWidgets.TryGetValue("CoverImagePath", out var p))
                    {
                        var path = p.Input.Text.Trim();
                        if (!string.IsNullOrEmpty(path) && File.Exists(path))
                        {
                            try { coverBox.Image?.Dispose(); using var fs = File.OpenRead(path); coverBox.Image = Image.FromStream(fs); }
                            catch { coverBox.Image = null; }
                        }
                        else coverBox.Image = null;
                    }
                }
                if (fieldWidgets.TryGetValue("Title", out var titleField)) titleField.Input.TextChanged += (_, _) => RefreshCover();
                if (fieldWidgets.TryGetValue("ISBN", out var isbnField)) isbnField.Input.TextChanged += (_, _) => RefreshCover();
                if (fieldWidgets.TryGetValue("CoverImagePath", out var coverField))
                {
                    coverField.Input.TextChanged += (_, _) => RefreshCover();
                    pickCover.Click += (_, _) =>
                    {
                        using var ofd = new OpenFileDialog { Filter = "Ảnh bìa (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png|Tất cả (*.*)|*.*" };
                        if (ofd.ShowDialog(dialog) == DialogResult.OK) coverField.Input.Text = ofd.FileName;
                    };
                }
                RefreshCover();
                sideCard.Controls.AddRange([pickCover, previewSub, previewTitle, coverBox]);
            }
            else
            {
                var tabProfile = new TabPage("Thông tin cá nhân") { BackColor = ModernTheme.Surface };
                var g1 = TwoColumnGrid();
                var profileCols = new[] { "MemberCode", "FullName", "DateOfBirth", "Gender", "Phone", "Email", "Organization", "Address" };
                int r = 0, c = 0;
                foreach (var col in profileCols)
                {
                    if (!fieldWidgets.TryGetValue(col, out var w)) continue;
                    bool span2 = col is "Address" or "Organization";
                    if (span2 && c == 1) { r++; c = 0; }
                    var cell = WrapField(Label(col), w.Meta["IS_NULLABLE"].ToString() == "NO", w.Display);
                    g1.Controls.Add(cell, c, r);
                    if (span2) { g1.SetColumnSpan(cell, 2); r++; c = 0; }
                    else { c++; if (c == 2) { r++; c = 0; } }
                }
                tabProfile.Controls.Add(g1);

                var tabCard = new TabPage("Thẻ thư viện & Ghi chú") { BackColor = ModernTheme.Surface };
                var g2 = TwoColumnGrid();
                var cardCols = new[] { "MemberTypeId", "MemberStatus", "ExpiredAt", "Notes" };
                r = 0; c = 0;
                foreach (var col in cardCols)
                {
                    if (!fieldWidgets.TryGetValue(col, out var w)) continue;
                    bool span2 = col is "MemberTypeId" or "Notes";
                    if (span2 && c == 1) { r++; c = 0; }
                    var cell = WrapField(Label(col), w.Meta["IS_NULLABLE"].ToString() == "NO", w.Display);
                    g2.Controls.Add(cell, c, r);
                    if (span2) { g2.SetColumnSpan(cell, 2); r++; c = 0; }
                    else { c++; if (c == 2) { r++; c = 0; } }
                }
                tabCard.Controls.Add(g2);
                tabs.TabPages.AddRange([tabProfile, tabCard]);

                var avatar = new Label
                {
                    Text = "ĐG",
                    BackColor = ModernTheme.AccentSoft,
                    ForeColor = ModernTheme.Accent,
                    Font = new Font("Segoe UI", 24f, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Top,
                    Height = 110
                };
                var namePreview = new Label { Text = "Độc giả mới", Font = ModernTheme.CardTitleFont, ForeColor = ModernTheme.TextPrimary, Dock = DockStyle.Top, Height = 44, TextAlign = ContentAlignment.MiddleCenter };
                var codePreview = new Label { Text = "Mã thẻ: —", Font = ModernTheme.SmallFont, ForeColor = ModernTheme.TextMuted, Dock = DockStyle.Top, Height = 24, TextAlign = ContentAlignment.MiddleCenter };
                var statusPreview = new Label { Text = "Active", Font = ModernTheme.LabelFont, ForeColor = ModernTheme.Success, BackColor = ModernTheme.SuccessSoft, Dock = DockStyle.Top, Height = 28, TextAlign = ContentAlignment.MiddleCenter };

                void RefreshMemberCard()
                {
                    string full = fieldWidgets.TryGetValue("FullName", out var f) ? f.Input.Text.Trim() : "";
                    string code = fieldWidgets.TryGetValue("MemberCode", out var mc) ? mc.Input.Text.Trim() : "";
                    string st = fieldWidgets.TryGetValue("MemberStatus", out var ms) && ms.Input is ComboBox cb && cb.SelectedValue is string sv ? sv : "Active";
                    namePreview.Text = string.IsNullOrEmpty(full) ? AppStrings.T("Độc giả mới", "New Member") : full;
                    codePreview.Text = string.IsNullOrEmpty(code) ? AppStrings.T("Mã thẻ: —", "Card: —") : AppStrings.T("Mã thẻ: ", "Card: ") + code;
                    var parts = full.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    avatar.Text = parts.Length >= 2 ? $"{char.ToUpper(parts[0][0])}{char.ToUpper(parts[^1][0])}" : (parts.Length == 1 ? parts[0][..Math.Min(2, parts[0].Length)].ToUpper() : "ĐG");
                    statusPreview.Text = AppStrings.EnumLabel("MemberStatus", st);
                    statusPreview.ForeColor = st == "Active" ? ModernTheme.Success : ModernTheme.Danger;
                    statusPreview.BackColor = st == "Active" ? ModernTheme.SuccessSoft : ModernTheme.DangerSoft;
                }
                if (fieldWidgets.TryGetValue("FullName", out var nf)) nf.Input.TextChanged += (_, _) => RefreshMemberCard();
                if (fieldWidgets.TryGetValue("MemberCode", out var cf)) cf.Input.TextChanged += (_, _) => RefreshMemberCard();
                if (fieldWidgets.TryGetValue("MemberStatus", out var sf) && sf.Input is ComboBox statusCombo) statusCombo.SelectedIndexChanged += (_, _) => RefreshMemberCard();
                RefreshMemberCard();
                sideCard.Controls.AddRange([statusPreview, codePreview, namePreview, avatar]);
            }

            shell.Controls.Add(tabs, 0, 0);
            shell.Controls.Add(sideCard, 1, 0);
            dialog.Controls.Add(shell);
        }
        else
        {
            var cardWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 12), BackColor = ModernTheme.Canvas };
            var card = ModernTheme.CreateCard(new Padding(4));
            card.Dock = DockStyle.Fill;
            var gridPanel = TwoColumnGrid();
            int r = 0, c = 0;
            foreach (var (col, w) in fieldWidgets)
            {
                bool span2 = fieldWidgets.Count <= 4 || col is "Description" or "Biography" or "Notes" or "Address" or "Website" or "Email";
                if (span2 && c == 1) { r++; c = 0; }
                var cell = WrapField(Label(col), w.Meta["IS_NULLABLE"].ToString() == "NO", w.Display);
                gridPanel.Controls.Add(cell, c, r);
                if (span2) { gridPanel.SetColumnSpan(cell, 2); r++; c = 0; }
                else { c++; if (c == 2) { r++; c = 0; } }
            }
            card.Controls.Add(gridPanel);
            cardWrap.Controls.Add(card);
            dialog.Controls.Add(cardWrap);
        }

        var cancel = ModernTheme.SecondaryButton("Hủy");
        cancel.DialogResult = DialogResult.Cancel;
        var save = ModernTheme.PrimaryButton("Lưu thay đổi", 120);
        dialog.Controls.Add(ModernTheme.CreateDialogFooter(save, cancel));
        dialog.AcceptButton = save;
        dialog.CancelButton = cancel;

        save.Click += (_, _) => Run(() =>
        {
            var values = new Dictionary<string, object?>();
            foreach (var (col, pair) in inputs)
            {
                var control = pair.Input;
                object? value = control switch
                {
                    CheckBox b => b.Checked,
                    DateTimePicker d => d.Checked ? d.Value.Date : null,
                    ComboBox cb when cb.DataSource != null => cb.SelectedValue,
                    _ => string.IsNullOrWhiteSpace(control.Text) ? null : control.Text.Trim()
                };
                if (!control.Enabled && original != null) value = original[col];
                if (value == DBNull.Value) value = null;
                if (value == null)
                {
                    if (original == null && pair.Meta["COLUMN_DEFAULT"] != DBNull.Value) continue;
                    if (pair.Meta["IS_NULLABLE"].ToString() == "NO") throw new Exception("Vui lòng nhập " + Label(col));
                }
                else if (value is string text)
                {
                    value = pair.Meta["DATA_TYPE"].ToString() switch
                    {
                        "int" => int.Parse(text),
                        "smallint" => short.Parse(text),
                        "decimal" => decimal.Parse(text),
                        _ => text
                    };
                }
                values[col] = value;
            }
            if (table == "BookCopies")
            {
                string cond = values.GetValueOrDefault("CopyCondition")?.ToString() ?? "";
                string st = values.GetValueOrDefault("CopyStatus")?.ToString() ?? "";
                if (cond == "Damaged" && st == "Available")
                    throw new Exception("Bản sách đang hư hỏng (Damaged) không thể đặt trạng thái Sẵn sàng (Available). Hãy chọn Withdrawn.");
            }
            if (table == "Books")
            {
                var selectedAuthors = authorPicker?.CheckedIndices.Cast<int>().Select(index => authorIds[index]).ToHashSet() ?? [];
                var selectedCategories = categoryPicker?.CheckedIndices.Cast<int>().Select(index => categoryIds[index]).ToHashSet() ?? [];
                db.SaveBook(schema, values, original, previousAuthors, selectedAuthors, previousCategories, selectedCategories);
            }
            else db.Save(table, schema, values, original);
            dialog.DialogResult = DialogResult.OK;
        });

        if (dialog.ShowDialog(this) == DialogResult.OK) LoadRows();
    }

    void Borrow()
    {
        using var dialog = ModernTheme.CreateDialog("Lập phiếu mượn sách", 560, 340);
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(24, 18, 24, 12),
            BackColor = ModernTheme.Canvas
        };

        var members = Lookup(db.Query("SELECT MemberId,FullName FROM dbo.Members WHERE MemberStatus='Active' AND (ExpiredAt IS NULL OR ExpiredAt>=CONVERT(date,GETDATE())) ORDER BY FullName"), "MemberId");
        var copies = Lookup(db.Query("SELECT c.BookCopyId,c.Barcode+' — '+b.Title AS Title FROM dbo.BookCopies c JOIN dbo.Books b ON c.BookId=b.BookId WHERE c.CopyStatus='Available' AND c.CopyCondition<>'Damaged' AND b.IsActive=1 ORDER BY b.Title, c.Barcode"), "BookCopyId");
        var due = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Value = DateTime.Today.AddDays(14), Dock = DockStyle.Top, Font = ModernTheme.BodyFont };

        body.Controls.Add(ModernTheme.FieldLabel("Độc giả (thẻ đang hoạt động)", true));
        body.Controls.Add(members);
        body.Controls.Add(ModernTheme.FieldLabel("Bản sách sẵn sàng cho mượn", true));
        body.Controls.Add(copies);
        body.Controls.Add(ModernTheme.FieldLabel("Hạn trả dự kiến", true));
        body.Controls.Add(due);

        members.SelectedValueChanged += (_, _) => Run(() =>
        {
            if (members.SelectedValue is int id)
            {
                var t = db.Query("SELECT mt.LoanPeriodDays FROM dbo.Members m JOIN dbo.MemberTypes mt ON m.MemberTypeId=mt.MemberTypeId WHERE MemberId=@id", new SqlParameter("@id", id));
                if (t.Rows.Count > 0)
                    due.Value = DateTime.Today.AddDays(Math.Min(Convert.ToInt32(t.Rows[0][0]), (due.MaxDate.Date - DateTime.Today).Days));
            }
        });

        var cancel = ModernTheme.SecondaryButton("Hủy");
        cancel.DialogResult = DialogResult.Cancel;
        var save = ModernTheme.PrimaryButton("Lập phiếu", 116);
        save.Click += (_, _) => Run(() =>
        {
            if (members.SelectedValue is not int member || copies.SelectedValue is not int copy)
                throw new Exception("Vui lòng chọn độc giả và bản sách.");
            db.Borrow(member, copy, due.Value);
            dialog.DialogResult = DialogResult.OK;
        });

        dialog.Controls.Add(body);
        dialog.Controls.Add(ModernTheme.CreateDialogFooter(save, cancel));
        dialog.AcceptButton = save;
        dialog.CancelButton = cancel;
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadRows();
    }

    void ReturnBook()
    {
        var row = Current();
        if (row["ReturnedAt"] != DBNull.Value || row["ItemStatus"].ToString() != "Borrowed")
            throw new Exception("Bản sách này đã được trả trước đó.");

        using var dialog = ModernTheme.CreateDialog("Xác nhận nhận trả sách", 420, 230);
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(24, 18, 24, 12),
            BackColor = ModernTheme.Canvas
        };
        var condition = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
        ModernTheme.StyleInput(condition);
        condition.Items.AddRange(options["CopyCondition"]);
        condition.SelectedItem = "Good";

        body.Controls.Add(ModernTheme.FieldLabel("Tình trạng bản sách khi trả", true));
        body.Controls.Add(condition);
        body.Controls.Add(new Label
        {
            Text = "Lưu ý: Nếu chọn Damaged (Hư hỏng), bản sách sẽ tự động chuyển sang trạng thái Withdrawn (ngừng cho mượn).",
            Font = ModernTheme.SmallFont,
            ForeColor = ModernTheme.TextMuted,
            AutoSize = true,
            MaximumSize = new Size(365, 0),
            Margin = new Padding(0, 10, 0, 0)
        });

        var cancel = ModernTheme.SecondaryButton("Hủy");
        cancel.DialogResult = DialogResult.Cancel;
        var confirm = ModernTheme.PrimaryButton("Xác nhận trả", 120);
        confirm.Click += (_, _) => Run(() =>
        {
            db.Return(Convert.ToInt32(row["LoanItemId"]), condition.Text);
            dialog.DialogResult = DialogResult.OK;
        });

        dialog.Controls.Add(body);
        dialog.Controls.Add(ModernTheme.CreateDialogFooter(confirm, cancel));
        dialog.AcceptButton = confirm;
        dialog.CancelButton = cancel;
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadRows();
    }
}
