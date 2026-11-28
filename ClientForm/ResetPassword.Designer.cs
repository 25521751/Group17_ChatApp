namespace ClientForm
{
    partial class ResetPassword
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
            btn_ConfirmNewPassword = new Button();
            lb_NewPassword = new Label();
            txt_NewPassword = new TextBox();
            ChangePasswordText = new Label();
            lb_ComfirmNewPassword = new Label();
            txt_ComfirmNewPassword = new TextBox();
            SuspendLayout();
            // 
            // btn_ConfirmNewPassword
            // 
            btn_ConfirmNewPassword.FlatStyle = FlatStyle.Flat;
            btn_ConfirmNewPassword.Location = new Point(226, 256);
            btn_ConfirmNewPassword.Name = "btn_ConfirmNewPassword";
            btn_ConfirmNewPassword.Size = new Size(143, 52);
            btn_ConfirmNewPassword.TabIndex = 35;
            btn_ConfirmNewPassword.Text = "Xác nhận";
            btn_ConfirmNewPassword.UseVisualStyleBackColor = true;
            btn_ConfirmNewPassword.Click += btn_ConfirmNewPassword_Click;
            // 
            // lb_NewPassword
            // 
            lb_NewPassword.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lb_NewPassword.AutoSize = true;
            lb_NewPassword.Font = new Font("Segoe UI", 17F);
            lb_NewPassword.ForeColor = Color.FromArgb(100, 116, 139);
            lb_NewPassword.Location = new Point(38, 133);
            lb_NewPassword.Name = "lb_NewPassword";
            lb_NewPassword.Size = new Size(161, 31);
            lb_NewPassword.TabIndex = 34;
            lb_NewPassword.Text = "Mật khẩu mới:";
            // 
            // txt_NewPassword
            // 
            txt_NewPassword.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txt_NewPassword.Font = new Font("Segoe UI", 15F);
            txt_NewPassword.Location = new Point(258, 130);
            txt_NewPassword.Name = "txt_NewPassword";
            txt_NewPassword.Size = new Size(329, 34);
            txt_NewPassword.TabIndex = 33;
            // 
            // ChangePasswordText
            // 
            ChangePasswordText.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            ChangePasswordText.AutoSize = true;
            ChangePasswordText.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            ChangePasswordText.ForeColor = Color.FromArgb(15, 23, 42);
            ChangePasswordText.Location = new Point(200, 73);
            ChangePasswordText.Name = "ChangePasswordText";
            ChangePasswordText.Size = new Size(219, 37);
            ChangePasswordText.TabIndex = 32;
            ChangePasswordText.Text = "ĐỔI MẬT KHẨU";
            // 
            // lb_ComfirmNewPassword
            // 
            lb_ComfirmNewPassword.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lb_ComfirmNewPassword.AutoSize = true;
            lb_ComfirmNewPassword.Font = new Font("Segoe UI", 17F);
            lb_ComfirmNewPassword.ForeColor = Color.FromArgb(100, 116, 139);
            lb_ComfirmNewPassword.Location = new Point(38, 194);
            lb_ComfirmNewPassword.Name = "lb_ComfirmNewPassword";
            lb_ComfirmNewPassword.Size = new Size(214, 31);
            lb_ComfirmNewPassword.TabIndex = 37;
            lb_ComfirmNewPassword.Text = "Xác nhận mật khẩu:";
            // 
            // txt_ComfirmNewPassword
            // 
            txt_ComfirmNewPassword.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txt_ComfirmNewPassword.Font = new Font("Segoe UI", 15F);
            txt_ComfirmNewPassword.Location = new Point(258, 191);
            txt_ComfirmNewPassword.Name = "txt_ComfirmNewPassword";
            txt_ComfirmNewPassword.Size = new Size(329, 34);
            txt_ComfirmNewPassword.TabIndex = 36;
            // 
            // ResetPassword
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(634, 391);
            Controls.Add(lb_ComfirmNewPassword);
            Controls.Add(txt_ComfirmNewPassword);
            Controls.Add(btn_ConfirmNewPassword);
            Controls.Add(lb_NewPassword);
            Controls.Add(txt_NewPassword);
            Controls.Add(ChangePasswordText);
            Name = "ResetPassword";
            Text = "ResetPassword";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Button btn_ConfirmNewPassword;
        private Label lb_NewPassword;
        private TextBox txt_NewPassword;
        private Label ChangePasswordText;
        private Label lb_ComfirmNewPassword;
        private TextBox txt_ComfirmNewPassword;
    }
}