using System.Text;

namespace ClientForm
{
    partial class TaoNhom
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            pnl_TuyChinhNhom = new Panel();
            btn_Tao = new Button();
            lb_Songuoi = new Label();
            lb_TaoNhom = new Label();
            txt_TenNhom = new TextBox();
            lb_TenNhom = new Label();
            pnl_TimKiem = new Panel();
            lb_TieuDe = new Label();
            txt_TimKiem = new TextBox();
            flp_DanhSachBanBe = new FlowLayoutPanel();
            pnl_TuyChinhNhom.SuspendLayout();
            pnl_TimKiem.SuspendLayout();
            SuspendLayout();
            // 
            // pnl_TuyChinhNhom
            // 
            pnl_TuyChinhNhom.BackColor = Color.White;
            pnl_TuyChinhNhom.BorderStyle = BorderStyle.FixedSingle;
            pnl_TuyChinhNhom.Controls.Add(btn_Tao);
            pnl_TuyChinhNhom.Controls.Add(lb_Songuoi);
            pnl_TuyChinhNhom.Controls.Add(lb_TaoNhom);
            pnl_TuyChinhNhom.Controls.Add(txt_TenNhom);
            pnl_TuyChinhNhom.Controls.Add(lb_TenNhom);
            pnl_TuyChinhNhom.Dock = DockStyle.Left;
            pnl_TuyChinhNhom.Location = new Point(0, 0);
            pnl_TuyChinhNhom.Name = "pnl_TuyChinhNhom";
            pnl_TuyChinhNhom.Size = new Size(292, 450);
            pnl_TuyChinhNhom.TabIndex = 0;
            // 
            // btn_Tao
            // 
            btn_Tao.Location = new Point(57, 281);
            btn_Tao.Name = "btn_Tao";
            btn_Tao.Size = new Size(144, 46);
            btn_Tao.TabIndex = 5;
            btn_Tao.Text = "TẠO NHÓM";
            btn_Tao.UseVisualStyleBackColor = true;
            btn_Tao.Click += btn_Tao_Click;
            // 
            // lb_Songuoi
            // 
            lb_Songuoi.AutoSize = true;
            lb_Songuoi.Location = new Point(17, 189);
            lb_Songuoi.Name = "lb_Songuoi";
            lb_Songuoi.Size = new Size(112, 15);
            lb_Songuoi.TabIndex = 4;
            lb_Songuoi.Text = "Số người đã chọn: 0";
            // 
            // lb_TaoNhom
            // 
            lb_TaoNhom.AutoSize = true;
            lb_TaoNhom.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            lb_TaoNhom.Location = new Point(44, 53);
            lb_TaoNhom.Name = "lb_TaoNhom";
            lb_TaoNhom.Size = new Size(205, 32);
            lb_TaoNhom.TabIndex = 3;
            lb_TaoNhom.Text = "TẠO NHÓM MỚI";
            // 
            // txt_TenNhom
            // 
            txt_TenNhom.Location = new Point(89, 135);
            txt_TenNhom.Name = "txt_TenNhom";
            txt_TenNhom.Size = new Size(173, 23);
            txt_TenNhom.TabIndex = 1;
            // 
            // lb_TenNhom
            // 
            lb_TenNhom.AutoSize = true;
            lb_TenNhom.Location = new Point(17, 138);
            lb_TenNhom.Name = "lb_TenNhom";
            lb_TenNhom.Size = new Size(66, 15);
            lb_TenNhom.TabIndex = 0;
            lb_TenNhom.Text = "Tên Nhóm:";
            // 
            // pnl_TimKiem
            // 
            pnl_TimKiem.BackColor = Color.White;
            pnl_TimKiem.BorderStyle = BorderStyle.FixedSingle;
            pnl_TimKiem.Controls.Add(lb_TieuDe);
            pnl_TimKiem.Controls.Add(txt_TimKiem);
            pnl_TimKiem.Dock = DockStyle.Top;
            pnl_TimKiem.Location = new Point(292, 0);
            pnl_TimKiem.Name = "pnl_TimKiem";
            pnl_TimKiem.Size = new Size(508, 86);
            pnl_TimKiem.TabIndex = 2;
            // 
            // lb_TieuDe
            // 
            lb_TieuDe.AutoSize = true;
            lb_TieuDe.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lb_TieuDe.Location = new Point(6, 8);
            lb_TieuDe.Name = "lb_TieuDe";
            lb_TieuDe.Size = new Size(114, 30);
            lb_TieuDe.TabIndex = 2;
            lb_TieuDe.Text = "TÌM KIẾM";
            // 
            // txt_TimKiem
            // 
            txt_TimKiem.BackColor = Color.FromArgb(241, 245, 249);
            txt_TimKiem.Font = new Font("Segoe UI", 12F);
            txt_TimKiem.Location = new Point(6, 50);
            txt_TimKiem.Name = "txt_TimKiem";
            txt_TimKiem.PlaceholderText = "Tìm Kiếm. . .";
            txt_TimKiem.Size = new Size(490, 29);
            txt_TimKiem.TabIndex = 1;
            txt_TimKiem.TextChanged += txt_TimKiem_TextChanged;
            // 
            // flp_DanhSachBanBe
            // 
            flp_DanhSachBanBe.AutoScroll = true;
            flp_DanhSachBanBe.Dock = DockStyle.Fill;
            flp_DanhSachBanBe.FlowDirection = FlowDirection.TopDown;
            flp_DanhSachBanBe.Location = new Point(292, 86);
            flp_DanhSachBanBe.Name = "flp_DanhSachBanBe";
            flp_DanhSachBanBe.Size = new Size(508, 364);
            flp_DanhSachBanBe.TabIndex = 3;
            flp_DanhSachBanBe.WrapContents = false;
            // 
            // TaoNhom
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(flp_DanhSachBanBe);
            Controls.Add(pnl_TimKiem);
            Controls.Add(pnl_TuyChinhNhom);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "TaoNhom";
            StartPosition = FormStartPosition.CenterParent;
            Text = "TaoNhom";
            pnl_TuyChinhNhom.ResumeLayout(false);
            pnl_TuyChinhNhom.PerformLayout();
            pnl_TimKiem.ResumeLayout(false);
            pnl_TimKiem.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Panel pnl_TuyChinhNhom;
        private Panel pnl_TimKiem;
        private TextBox txt_TimKiem;
        private FlowLayoutPanel flp_DanhSachBanBe;
        private TextBox txt_TenNhom;
        private Label lb_TenNhom;
        private Label lb_TieuDe;
        private Label lb_Songuoi;
        private Label lb_TaoNhom;
        private Button btn_Tao;
    }
}