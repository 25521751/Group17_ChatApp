namespace ClientForm
{
    partial class Profile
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
            txt_Info = new RichTextBox();
            ln_DisplayUsername = new Label();
            lb_Info = new Label();
            lb_Username = new Label();
            Avatar = new PictureBox();
            lb_TieuDeTaiKhoan = new Label();
            ((System.ComponentModel.ISupportInitialize)Avatar).BeginInit();
            SuspendLayout();
            // 
            // txt_Info
            // 
            txt_Info.Anchor = AnchorStyles.Top;
            txt_Info.Location = new Point(143, 317);
            txt_Info.Name = "txt_Info";
            txt_Info.ReadOnly = true;
            txt_Info.Size = new Size(494, 76);
            txt_Info.TabIndex = 15;
            txt_Info.Text = "";
            // 
            // ln_DisplayUsername
            // 
            ln_DisplayUsername.Anchor = AnchorStyles.Top;
            ln_DisplayUsername.AutoSize = true;
            ln_DisplayUsername.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
            ln_DisplayUsername.Location = new Point(275, 182);
            ln_DisplayUsername.Name = "ln_DisplayUsername";
            ln_DisplayUsername.Size = new Size(231, 31);
            ln_DisplayUsername.TabIndex = 14;
            ln_DisplayUsername.Text = "DISPLAYUSERNAME";
            // 
            // lb_Info
            // 
            lb_Info.Anchor = AnchorStyles.Top;
            lb_Info.AutoSize = true;
            lb_Info.Font = new Font("Segoe UI", 17F);
            lb_Info.Location = new Point(275, 266);
            lb_Info.Name = "lb_Info";
            lb_Info.Size = new Size(226, 31);
            lb_Info.TabIndex = 13;
            lb_Info.Text = "Thông Tin Giới Thiệu";
            // 
            // lb_Username
            // 
            lb_Username.Anchor = AnchorStyles.Top;
            lb_Username.AutoSize = true;
            lb_Username.Font = new Font("Segoe UI", 13F);
            lb_Username.Location = new Point(335, 213);
            lb_Username.Name = "lb_Username";
            lb_Username.Size = new Size(104, 25);
            lb_Username.TabIndex = 11;
            lb_Username.Text = "USERNAME";
            // 
            // Avatar
            // 
            Avatar.Anchor = AnchorStyles.Top;
            Avatar.BackColor = SystemColors.ActiveCaption;
            Avatar.Location = new Point(353, 96);
            Avatar.Name = "Avatar";
            Avatar.Size = new Size(70, 70);
            Avatar.SizeMode = PictureBoxSizeMode.StretchImage;
            Avatar.TabIndex = 10;
            Avatar.TabStop = false;
            // 
            // lb_TieuDeTaiKhoan
            // 
            lb_TieuDeTaiKhoan.AutoSize = true;
            lb_TieuDeTaiKhoan.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            lb_TieuDeTaiKhoan.ForeColor = Color.FromArgb(15, 23, 42);
            lb_TieuDeTaiKhoan.Location = new Point(39, 25);
            lb_TieuDeTaiKhoan.Name = "lb_TieuDeTaiKhoan";
            lb_TieuDeTaiKhoan.Size = new Size(165, 37);
            lb_TieuDeTaiKhoan.TabIndex = 9;
            lb_TieuDeTaiKhoan.Text = "TÀI KHOẢN";
            // 
            // Profile
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            ClientSize = new Size(763, 439);
            Controls.Add(txt_Info);
            Controls.Add(ln_DisplayUsername);
            Controls.Add(lb_Info);
            Controls.Add(lb_Username);
            Controls.Add(Avatar);
            Controls.Add(lb_TieuDeTaiKhoan);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "Profile";
            Text = "Profile";
            ((System.ComponentModel.ISupportInitialize)Avatar).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private RichTextBox txt_Info;
        private Label ln_DisplayUsername;
        private Label lb_Info;
        private Label lb_Username;
        private PictureBox Avatar;
        private Label lb_TieuDeTaiKhoan;
    }
}