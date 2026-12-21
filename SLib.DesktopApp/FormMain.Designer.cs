namespace SLib.DesktopApp
{
    partial class FormMain
    {

        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            menuMain = new MenuStrip();
            mniSytem = new ToolStripMenuItem();
            mniConfig = new ToolStripMenuItem();
            mniExit = new ToolStripMenuItem();
            mniDataDictoinnary = new ToolStripMenuItem();
            mniPublisher = new ToolStripMenuItem();
            mniAuthor = new ToolStripMenuItem();
            mniCategory = new ToolStripMenuItem();
            mniLanguages = new ToolStripMenuItem();
            mniLocation = new ToolStripMenuItem();
            mniBook = new ToolStripMenuItem();
            mniMenber = new ToolStripMenuItem();
            phânLoạiĐộcGiảToolStripMenuItem = new ToolStripMenuItem();
            hồSơĐộcGiáToolStripMenuItem = new ToolStripMenuItem();
            quảnLýMượnTrảToolStripMenuItem = new ToolStripMenuItem();
            mniLoanBorow = new ToolStripMenuItem();
            mniLoanPay = new ToolStripMenuItem();
            traCứuDữLiệuToolStripMenuItem = new ToolStripMenuItem();
            mniExtract = new ToolStripMenuItem();
            mniExtractMember = new ToolStripMenuItem();
            báoCáoThốngKêToolStripMenuItem = new ToolStripMenuItem();
            menuMain.SuspendLayout();
            SuspendLayout();

            menuMain.ImageScalingSize = new Size(20, 20);
            menuMain.Items.AddRange(new ToolStripItem[] { mniSytem, mniDataDictoinnary, mniBook, mniMenber, quảnLýMượnTrảToolStripMenuItem, traCứuDữLiệuToolStripMenuItem, báoCáoThốngKêToolStripMenuItem });
            menuMain.Location = new Point(0, 0);
            menuMain.Name = "menuMain";
            menuMain.Size = new Size(956, 28);
            menuMain.TabIndex = 1;
            menuMain.Text = "menuStrip1";

            mniSytem.DropDownItems.AddRange(new ToolStripItem[] { mniConfig, mniExit });
            mniSytem.Name = "mniSytem";
            mniSytem.Size = new Size(88, 24);
            mniSytem.Text = "Hệ Thống";

            mniConfig.Name = "mniConfig";
            mniConfig.Size = new Size(198, 26);
            mniConfig.Text = "Cấu hình kết nối";

            mniExit.Name = "mniExit";
            mniExit.Size = new Size(198, 26);
            mniExit.Text = "Thoát";

            mniDataDictoinnary.DropDownItems.AddRange(new ToolStripItem[] { mniPublisher, mniAuthor, mniCategory, mniLanguages, mniLocation });
            mniDataDictoinnary.Name = "mniDataDictoinnary";
            mniDataDictoinnary.Size = new Size(90, 24);
            mniDataDictoinnary.Text = "Danh mục";

            mniPublisher.Name = "mniPublisher";
            mniPublisher.Size = new Size(224, 26);
            mniPublisher.Text = "Nhà xuất bản";
            mniPublisher.Click += this.mniPublisher_Click;

            mniAuthor.Name = "mniAuthor";
            mniAuthor.Size = new Size(224, 26);
            mniAuthor.Text = "Tác giả";

            mniCategory.Name = "mniCategory";
            mniCategory.Size = new Size(224, 26);
            mniCategory.Text = "Thể loại sách";

            mniLanguages.Name = "mniLanguages";
            mniLanguages.Size = new Size(224, 26);
            mniLanguages.Text = "Ngôn ngữ";

            mniLocation.Name = "mniLocation";
            mniLocation.Size = new Size(224, 26);
            mniLocation.Text = "Nơi lưu trữ sách";

            mniBook.Name = "mniBook";
            mniBook.Size = new Size(106, 24);
            mniBook.Text = "Quản lý sách";

            mniMenber.DropDownItems.AddRange(new ToolStripItem[] { phânLoạiĐộcGiảToolStripMenuItem, hồSơĐộcGiáToolStripMenuItem });
            mniMenber.Name = "mniMenber";
            mniMenber.Size = new Size(75, 24);
            mniMenber.Text = "Độc giả";

            phânLoạiĐộcGiảToolStripMenuItem.Name = "phânLoạiĐộcGiảToolStripMenuItem";
            phânLoạiĐộcGiảToolStripMenuItem.Size = new Size(224, 26);
            phânLoạiĐộcGiảToolStripMenuItem.Text = "Phân loại độc giả";

            hồSơĐộcGiáToolStripMenuItem.Name = "hồSơĐộcGiáToolStripMenuItem";
            hồSơĐộcGiáToolStripMenuItem.Size = new Size(224, 26);
            hồSơĐộcGiáToolStripMenuItem.Text = "Hồ sơ độc giá";

            quảnLýMượnTrảToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { mniLoanBorow, mniLoanPay });
            quảnLýMượnTrảToolStripMenuItem.Name = "quảnLýMượnTrảToolStripMenuItem";
            quảnLýMượnTrảToolStripMenuItem.Size = new Size(138, 24);
            quảnLýMượnTrảToolStripMenuItem.Text = "Quản lý mượn trả";

            mniLoanBorow.Name = "mniLoanBorow";
            mniLoanBorow.Size = new Size(200, 26);
            mniLoanBorow.Text = "Lập phiếu mượn";

            mniLoanPay.Name = "mniLoanPay";
            mniLoanPay.Size = new Size(200, 26);
            mniLoanPay.Text = "Trả sách";

            traCứuDữLiệuToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { mniExtract, mniExtractMember });
            traCứuDữLiệuToolStripMenuItem.Name = "traCứuDữLiệuToolStripMenuItem";
            traCứuDữLiệuToolStripMenuItem.Size = new Size(121, 24);
            traCứuDữLiệuToolStripMenuItem.Text = "Tra cứu dữ liệu";

            mniExtract.Name = "mniExtract";
            mniExtract.Size = new Size(194, 26);
            mniExtract.Text = "Tra cứu sách";

            mniExtractMember.Name = "mniExtractMember";
            mniExtractMember.Size = new Size(194, 26);
            mniExtractMember.Text = "Tra cứu độc giả";

            báoCáoThốngKêToolStripMenuItem.Name = "báoCáoThốngKêToolStripMenuItem";
            báoCáoThốngKêToolStripMenuItem.Size = new Size(152, 24);
            báoCáoThốngKêToolStripMenuItem.Text = "Báo cáo - Thống kê";

            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(956, 517);
            Controls.Add(menuMain);
            MainMenuStrip = menuMain;
            Name = "FormMain";
            Text = "Quản lý thư viện";
            WindowState = FormWindowState.Maximized;
            menuMain.ResumeLayout(false);
            menuMain.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private MenuStrip menuMain;
        private ToolStripMenuItem mniSytem;
        private ToolStripMenuItem mniConfig;
        private ToolStripMenuItem mniExit;
        private ToolStripMenuItem mniDataDictoinnary;
        private ToolStripMenuItem mniPublisher;
        private ToolStripMenuItem mniAuthor;
        private ToolStripMenuItem mniCategory;
        private ToolStripMenuItem mniLanguages;
        private ToolStripMenuItem mniLocation;
        private ToolStripMenuItem mniBook;
        private ToolStripMenuItem mniMenber;
        private ToolStripMenuItem phânLoạiĐộcGiảToolStripMenuItem;
        private ToolStripMenuItem hồSơĐộcGiáToolStripMenuItem;
        private ToolStripMenuItem quảnLýMượnTrảToolStripMenuItem;
        private ToolStripMenuItem mniLoanBorow;
        private ToolStripMenuItem mniLoanPay;
        private ToolStripMenuItem traCứuDữLiệuToolStripMenuItem;
        private ToolStripMenuItem mniExtract;
        private ToolStripMenuItem mniExtractMember;
        private ToolStripMenuItem báoCáoThốngKêToolStripMenuItem;
    }
}
