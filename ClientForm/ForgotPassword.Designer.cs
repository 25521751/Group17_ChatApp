namespace ClientForm
{
    partial class ForgotPassword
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
            lb_Email = new Label();
            txt_Email = new TextBox();
            Emailtext = new Label();
            btn_SendOTP = new Button();
            SuspendLayout();
            // 
            // lb_Email
            // 
            lb_Email.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lb_Email.AutoSize = true;
            lb_Email.Font = new Font("Segoe UI", 17F);
            lb_Email.ForeColor = Color.FromArgb(100, 116, 139);
            lb_Email.Location = new Point(77, 183);
            lb_Email.Name = "lb_Email";
            lb_Email.Size = new Size(75, 31);
            lb_Email.TabIndex = 26;
            lb_Email.Text = "Email:";
            // 
            // txt_Email
            // 
            txt_Email.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txt_Email.Font = new Font("Segoe UI", 15F);
            txt_Email.Location = new Point(193, 180);
            txt_Email.Name = "txt_Email";
            txt_Email.Size = new Size(325, 34);
            txt_Email.TabIndex = 24;
            // 
            // Emailtext
            // 
            Emailtext.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Emailtext.AutoSize = true;
            Emailtext.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            Emailtext.ForeColor = Color.FromArgb(15, 23, 42);
            Emailtext.Location = new Point(193, 75);
            Emailtext.Name = "Emailtext";
            Emailtext.Size = new Size(245, 37);
            Emailtext.TabIndex = 23;
            Emailtext.Text = "QUÊN MẬT KHẨU";
            // 
            // btn_SendOTP
            // 
            btn_SendOTP.FlatStyle = FlatStyle.Flat;
            btn_SendOTP.Location = new Point(225, 272);
            btn_SendOTP.Name = "btn_SendOTP";
            btn_SendOTP.Size = new Size(143, 52);
            btn_SendOTP.TabIndex = 27;
            btn_SendOTP.Text = "Gửi mã OTP";
            btn_SendOTP.UseVisualStyleBackColor = true;
            btn_SendOTP.Click += btn_SendOTP_Click;
            // 
            // ForgotPassword
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(634, 391);
            Controls.Add(btn_SendOTP);
            Controls.Add(lb_Email);
            Controls.Add(txt_Email);
            Controls.Add(Emailtext);
            Name = "ForgotPassword";
            Text = "ForgotPassword";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private Label lb_Email;
        private TextBox txt_Email;
        private Label Emailtext;
        private Button btn_SendOTP;
    }
}