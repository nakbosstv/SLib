using System.Reflection;

namespace SLib.DesktopApp;

internal static class ModernTheme
{
    public static readonly Color Canvas = Color.FromArgb(244, 247, 252);
    public static readonly Color Surface = Color.White;
    public static readonly Color SurfaceMuted = Color.FromArgb(236, 242, 250);
    public static readonly Color GridHeaderBg = Color.FromArgb(230, 238, 249);
    public static readonly Color GridAltRow = Color.FromArgb(248, 250, 254);
    public static readonly Color Border = Color.FromArgb(209, 222, 238);
    public static readonly Color BorderStrong = Color.FromArgb(180, 200, 224);

    public static readonly Color TextPrimary = Color.FromArgb(24, 42, 68);
    public static readonly Color TextSecondary = Color.FromArgb(67, 88, 117);
    public static readonly Color TextMuted = Color.FromArgb(106, 126, 152);

    public static readonly Color SidebarBg = Color.FromArgb(28, 45, 70);
    public static readonly Color SidebarHover = Color.FromArgb(40, 62, 94);
    public static readonly Color SidebarActive = Color.FromArgb(46, 76, 118);
    public static readonly Color SidebarBorder = Color.FromArgb(45, 68, 102);
    public static readonly Color SidebarSection = Color.FromArgb(148, 179, 214);
    public static readonly Color SidebarIndicator = Color.FromArgb(96, 165, 250);

    public static readonly Color Accent = Color.FromArgb(30, 78, 140);
    public static readonly Color AccentHover = Color.FromArgb(23, 62, 114);
    public static readonly Color AccentSoft = Color.FromArgb(234, 242, 252);
    public static readonly Color AccentText = Color.FromArgb(24, 58, 106);

    public static readonly Color Success = Color.FromArgb(24, 118, 68);
    public static readonly Color SuccessSoft = Color.FromArgb(238, 247, 242);
    public static readonly Color Warning = Color.FromArgb(154, 92, 18);
    public static readonly Color WarningSoft = Color.FromArgb(244, 248, 253);
    public static readonly Color Danger = Color.FromArgb(185, 28, 28);
    public static readonly Color DangerSoft = Color.FromArgb(253, 244, 244);
    public static readonly Color DangerBorder = Color.FromArgb(228, 188, 188);

    public static readonly Font BrandFont = new("Segoe UI", 14.5f, FontStyle.Bold);
    public static readonly Font PageTitleFont = new("Segoe UI", 15f, FontStyle.Bold);
    public static readonly Font SectionFont = new("Segoe UI", 8.5f, FontStyle.Bold);
    public static readonly Font CardTitleFont = new("Segoe UI", 10f, FontStyle.Bold);
    public static readonly Font BodyFont = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font BodyBoldFont = new("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font SmallFont = new("Segoe UI", 8.75f, FontStyle.Regular);
    public static readonly Font LabelFont = new("Segoe UI", 9f, FontStyle.Bold);
    public static readonly Font MetricFont = new("Segoe UI", 21f, FontStyle.Bold);

    public static Button PrimaryButton(string text, int minWidth = 96)
    {
        var button = CreateBaseButton(text, minWidth);
        button.BackColor = Accent;
        button.ForeColor = Color.White;
        button.Font = BodyBoldFont;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = Accent;
        button.FlatAppearance.MouseOverBackColor = AccentHover;
        button.FlatAppearance.MouseDownBackColor = SidebarBg;
        return button;
    }

    public static Button SecondaryButton(string text, int minWidth = 84)
    {
        var button = CreateBaseButton(text, minWidth);
        button.BackColor = Surface;
        button.ForeColor = TextPrimary;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = BorderStrong;
        button.FlatAppearance.MouseOverBackColor = AccentSoft;
        button.FlatAppearance.MouseDownBackColor = GridHeaderBg;
        return button;
    }

    public static Button DangerButton(string text, int minWidth = 84)
    {
        var button = CreateBaseButton(text, minWidth);
        button.BackColor = Surface;
        button.ForeColor = Danger;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = DangerBorder;
        button.FlatAppearance.MouseOverBackColor = DangerSoft;
        button.FlatAppearance.MouseDownBackColor = DangerBorder;
        return button;
    }

    static Button CreateBaseButton(string text, int minWidth) => new()
    {
        Text = text,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        MinimumSize = new Size(minWidth, 32),
        Height = 32,
        Padding = new Padding(12, 0, 12, 0),
        Margin = new Padding(0, 0, 6, 4),
        FlatStyle = FlatStyle.Flat,
        Font = BodyFont,
        Cursor = Cursors.Hand,
        UseMnemonic = false,
        UseVisualStyleBackColor = false
    };

    public static Panel CreateCard(Padding? padding = null)
    {
        var panel = new Panel
        {
            BackColor = Surface,
            Padding = padding ?? new Padding(1),
            Margin = Padding.Empty
        };
        panel.Paint += (s, e) =>
        {
            if (s is not Panel p) return;
            using var pen = new Pen(Border, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
        };
        panel.Resize += (s, _) => (s as Panel)?.Invalidate();
        return panel;
    }

    public static GroupBox CreateGroupBox(string title, Padding? padding = null) => new()
    {
        Text = title.Replace("&", "&&"),
        Font = CardTitleFont,
        ForeColor = AccentText,
        BackColor = Surface,
        Padding = padding ?? new Padding(12, 8, 12, 12),
        Margin = Padding.Empty
    };

    public static Control CreatePageHeader(string title, string subtitle, Control? rightAction = null)
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = rightAction == null ? 1 : 2,
            RowCount = 1,
            BackColor = Surface,
            Padding = new Padding(20, 14, 20, 12),
            Margin = Padding.Empty
        };
        header.Paint += (s, e) =>
        {
            if (s is not Control c) return;
            using var pen = new Pen(Border, 1);
            e.Graphics.DrawLine(pen, 0, c.Height - 1, c.Width, c.Height - 1);
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        if (rightAction != null) header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var titles = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        titles.Controls.Add(new Label
        {
            Text = title,
            Font = PageTitleFont,
            ForeColor = AccentText,
            AutoSize = true,
            UseMnemonic = false,
            Margin = new Padding(0, 0, 0, 2)
        });
        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            titles.Controls.Add(new Label
            {
                Text = subtitle,
                Font = SmallFont,
                ForeColor = TextMuted,
                AutoSize = true,
                UseMnemonic = false,
                Margin = Padding.Empty
            });
        }
        header.Controls.Add(titles, 0, 0);

        if (rightAction != null)
        {
            rightAction.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            rightAction.Margin = new Padding(16, 4, 0, 0);
            header.Controls.Add(rightAction, 1, 0);
        }
        return header;
    }

    public static Control CreateSearchBox(TextBox search, string placeholder, int width = 260)
    {
        search.BorderStyle = BorderStyle.FixedSingle;
        search.BackColor = Surface;
        search.ForeColor = TextPrimary;
        search.Font = BodyFont;
        search.PlaceholderText = placeholder;
        search.Width = width;
        search.Margin = new Padding(0, 3, 10, 4);
        return search;
    }

    public static void StyleGrid(DataGridView grid, bool fillColumns = true)
    {
        typeof(DataGridView)
            .GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)?
            .SetValue(grid, true);

        grid.Dock = DockStyle.Fill;
        grid.BackgroundColor = Surface;
        grid.BorderStyle = BorderStyle.FixedSingle;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = SurfaceMuted;
        grid.EnableHeadersVisualStyles = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = fillColumns ? DataGridViewAutoSizeColumnsMode.Fill : DataGridViewAutoSizeColumnsMode.DisplayedCells;
        grid.ScrollBars = ScrollBars.Vertical;

        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = GridHeaderBg,
            ForeColor = AccentText,
            Font = LabelFont,
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            Padding = new Padding(8, 7, 8, 7),
            SelectionBackColor = GridHeaderBg,
            SelectionForeColor = AccentText,
            WrapMode = DataGridViewTriState.True
        };

        grid.RowTemplate.Height = 34;
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Surface,
            ForeColor = TextPrimary,
            Font = BodyFont,
            Padding = new Padding(8, 3, 8, 3),
            SelectionBackColor = AccentSoft,
            SelectionForeColor = AccentText,
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };
        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = GridAltRow
        };
    }

    public static Form CreateDialog(string title, int width, int height) => new()
    {
        Text = title,
        ClientSize = new Size(width, height),
        StartPosition = FormStartPosition.CenterParent,
        FormBorderStyle = FormBorderStyle.FixedDialog,
        MinimizeBox = false,
        MaximizeBox = false,
        BackColor = Canvas,
        ForeColor = TextPrimary,
        Font = BodyFont,
        AutoScaleMode = AutoScaleMode.Font
    };

    public static Label FieldLabel(string text, bool required = false) => new()
    {
        Text = required ? text + " *" : text,
        Font = LabelFont,
        ForeColor = TextSecondary,
        AutoSize = true,
        UseMnemonic = false,
        Margin = new Padding(0, 6, 0, 3)
    };

    public static void StyleInput(Control control)
    {
        control.Font = BodyFont;
        control.ForeColor = TextPrimary;
        if (control is TextBox tb)
        {
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.BackColor = Surface;
        }
        else if (control is ComboBox cb)
        {
            cb.FlatStyle = FlatStyle.Standard;
            cb.BackColor = Surface;
        }
        else if (control is NumericUpDown num)
        {
            num.BorderStyle = BorderStyle.FixedSingle;
            num.BackColor = Surface;
        }
        else if (control is CheckedListBox clb)
        {
            clb.BorderStyle = BorderStyle.FixedSingle;
            clb.BackColor = Surface;
        }
    }

    public static Panel CreateDialogFooter(params Control[] buttonsRightToLeft)
    {
        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 58,
            BackColor = Surface,
            Padding = new Padding(20, 12, 20, 12)
        };
        footer.Paint += (s, e) =>
        {
            if (s is not Panel p) return;
            using var pen = new Pen(Border, 1);
            e.Graphics.DrawLine(pen, 0, 0, p.Width, 0);
        };
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent
        };
        foreach (var btn in buttonsRightToLeft)
        {
            btn.Margin = new Padding(8, 0, 0, 0);
            flow.Controls.Add(btn);
        }
        footer.Controls.Add(flow);
        return footer;
    }

    public static void ApplyStatusFormatting(DataGridViewCellFormattingEventArgs e, string columnName)
    {
        if (e.Value == null || e.Value == DBNull.Value) return;
        if (e.Value is DateTime dt)
        {
            e.Value = columnName is "CreatedAt" or "UpdatedAt" or "RegisteredAt" || dt.TimeOfDay == TimeSpan.Zero
                ? dt.ToString("dd/MM/yyyy")
                : dt.ToString("dd/MM/yyyy HH:mm");
            e.FormattingApplied = true;
            return;
        }
        var text = e.Value.ToString();
        if (string.IsNullOrEmpty(text)) return;

        if (columnName is "CopyStatus" or "MemberStatus" or "LoanStatus" or "ItemStatus" or "CopyCondition" or "ReturnCondition" or "Gender" or "HoldStatus" or "FineStatus" or "FineType")
        {
            if (columnName != "Gender")
            {
                Color fg = text switch
                {
                    "Available" or "Active" or "Completed" or "Returned" or "New" or "Good" or "Waiting" or "Paid" or "Approved" => Accent,
                    "OnLoan" or "Borrowed" or "Reserved" or "Fair" or "Expired" => Warning,
                    "Damaged" or "Suspended" or "Lost" or "Cancelled" or "Unpaid" => Danger,
                    "Withdrawn" or "Closed" or "Waived" => TextMuted,
                    _ => TextPrimary
                };
                if (e.CellStyle != null)
                {
                    e.CellStyle.ForeColor = fg;
                    e.CellStyle.Font = LabelFont;
                }
            }
            e.Value = AppStrings.EnumLabel(columnName, text);
            e.FormattingApplied = true;
        }
    }

    public sealed class FlatToolStripRenderer() : ToolStripProfessionalRenderer(new FlatColorTable())
    {
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using var pen = new Pen(Border, 1);
            if (e.ToolStrip is MenuStrip)
                e.Graphics.DrawLine(pen, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
            else if (e.ToolStrip is StatusStrip)
                e.Graphics.DrawLine(pen, 0, 0, e.ToolStrip.Width, 0);
            else
                e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }
    }

    sealed class FlatColorTable : ProfessionalColorTable
    {
        public override Color MenuStripGradientBegin => Surface;
        public override Color MenuStripGradientEnd => Surface;
        public override Color StatusStripGradientBegin => Surface;
        public override Color StatusStripGradientEnd => Surface;
        public override Color ToolStripDropDownBackground => Surface;
        public override Color ImageMarginGradientBegin => Surface;
        public override Color ImageMarginGradientMiddle => Surface;
        public override Color ImageMarginGradientEnd => Surface;
        public override Color MenuBorder => Border;
        public override Color MenuItemBorder => Border;
        public override Color MenuItemSelected => AccentSoft;
        public override Color MenuItemSelectedGradientBegin => AccentSoft;
        public override Color MenuItemSelectedGradientEnd => AccentSoft;
        public override Color MenuItemPressedGradientBegin => GridHeaderBg;
        public override Color MenuItemPressedGradientEnd => GridHeaderBg;
        public override Color SeparatorDark => Border;
        public override Color SeparatorLight => Border;
    }
}
