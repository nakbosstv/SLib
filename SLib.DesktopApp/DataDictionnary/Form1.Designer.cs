namespace SLib.DesktopApp.DataDictionnary
{
    partial class Form1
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
            panel1 = new Panel();
            button2 = new Button();
            button1 = new Button();
            btn = new Button();
            txtSeachValue = new TextBox();
            label1 = new Label();
            panel2 = new Panel();
            dataGridView1 = new DataGridView();
            panel1.SuspendLayout();
            panel2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView1).BeginInit();
            SuspendLayout();

            panel1.Controls.Add(button2);
            panel1.Controls.Add(button1);
            panel1.Controls.Add(btn);
            panel1.Controls.Add(txtSeachValue);
            panel1.Controls.Add(label1);
            panel1.Dock = DockStyle.Top;
            panel1.Location = new Point(0, 0);
            panel1.Name = "panel1";
            panel1.Size = new Size(796, 96);
            panel1.TabIndex = 0;

            button2.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            button2.Location = new Point(690, 5);
            button2.Name = "button2";
            button2.Size = new Size(94, 29);
            button2.TabIndex = 0;
            button2.Text = "Xóa";
            button2.UseVisualStyleBackColor = true;

            button1.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            button1.Location = new Point(590, 5);
            button1.Name = "button1";
            button1.Size = new Size(94, 29);
            button1.TabIndex = 3;
            button1.Text = "Sửa";
            button1.UseVisualStyleBackColor = true;

            btn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn.Location = new Point(490, 5);
            btn.Name = "btn";
            btn.Size = new Size(94, 29);
            btn.TabIndex = 2;
            btn.Text = "Bổ sung";
            btn.UseVisualStyleBackColor = true;

            txtSeachValue.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtSeachValue.Location = new Point(95, 6);
            txtSeachValue.Name = "txtSeachValue";
            txtSeachValue.Size = new Size(389, 27);
            txtSeachValue.TabIndex = 1;

            label1.AutoSize = true;
            label1.Location = new Point(12, 9);
            label1.Name = "label1";
            label1.Size = new Size(77, 20);
            label1.TabIndex = 0;
            label1.Text = "Tìm kiếm: ";

            panel2.Controls.Add(dataGridView1);
            panel2.Dock = DockStyle.Fill;
            panel2.Location = new Point(0, 96);
            panel2.Name = "panel2";
            panel2.Size = new Size(796, 354);
            panel2.TabIndex = 1;

            dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView1.Location = new Point(0, 0);
            dataGridView1.Name = "dataGridView1";
            dataGridView1.RowHeadersWidth = 51;
            dataGridView1.Size = new Size(796, 354);
            dataGridView1.TabIndex = 4;

            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(796, 450);
            Controls.Add(panel2);
            Controls.Add(panel1);
            Name = "Form1";
            Text = "Quản lý nhà xuất bản";
            panel1.ResumeLayout(false);
            panel1.PerformLayout();
            panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dataGridView1).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private Panel panel1;
        private Button button1;
        private Button btn;
        private TextBox txtSeachValue;
        private Label label1;
        private Panel panel2;
        private Button button2;
        private DataGridView dataGridView1;
    }
}