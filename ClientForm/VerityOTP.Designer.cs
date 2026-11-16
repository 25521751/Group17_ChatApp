namespace ClientForm
{
    partial class VerityOTP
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
            components = new System.ComponentModel.Container();
            btn_ConfirmOTP = new Button();
            lb_OTP = new Label();
            txt_OTP = new TextBox();
            OTPtext = new Label();
            btn_ReSendOTP = new Button();
            TimerReSend = new System.Windows.Forms.Timer(components);
            lb_Info = new Label();
            SuspendLayout();
            // 
            // btn_ConfirmOTP
            // 
            btn_ConfirmOTP.FlatStyle = FlatStyle.Flat;
            btn_ConfirmOTP.Location = new Point(143, 268);
            btn_ConfirmOTP.Name = "btn_ConfirmOTP";
            btn_ConfirmOTP.Size = new Size(143, 52);
            btn_ConfirmOTP.TabIndex = 31;
            btn_ConfirmOTP.Text = "Xác nhận";
            btn_ConfirmOTP.UseVisualStyleBackColor = true;
            btn_ConfirmOTP.Click += btn_ConfirmOTP_Click;
            // 
            // lb_OTP
            // 
            lb_OTP.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lb_OTP.AutoSize = true;
            lb_OTP.Font = new Font("Segoe UI", 17F);
            lb_OTP.ForeColor = Color.FromArgb(100, 116, 139);
            lb_OTP.Location = new Point(77, 184);
            lb_OTP.Name = "lb_OTP";
            lb_OTP.Size = new Size(60, 31);
            lb_OTP.TabIndex = 30;
            lb_OTP.Text = "OTP:";
            // 
            // txt_OTP
            // 
            txt_OTP.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txt_OTP.Font = new Font("Segoe UI", 15F);
            txt_OTP.Location = new Point(190, 181);
            txt_OTP.Name = "txt_OTP";
            txt_OTP.Size = new Size(325, 34);
            txt_OTP.TabIndex = 29;
            // 
            // OTPtext
            // 
            OTPtext.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            OTPtext.AutoSize = true;
            OTPtext.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            OTPtext.ForeColor = Color.FromArgb(15, 23, 42);
            OTPtext.Location = new Point(143, 71);
            OTPtext.Name = "OTPtext";
            OTPtext.Size = new Size(337, 37);
            OTPtext.TabIndex = 28;
            OTPtext.Text = "NHẬP MÃ OTP 6 CHỮ SỐ";
            // 
            // btn_ReSendOTP
            // 
            btn_ReSendOTP.FlatStyle = FlatStyle.Flat;
            btn_ReSendOTP.Location = new Point(337, 268);
            btn_ReSendOTP.Name = "btn_ReSendOTP";
            btn_ReSendOTP.Size = new Size(143, 52);
            btn_ReSendOTP.TabIndex = 32;
            btn_ReSendOTP.Text = "Gửi lại mã";
            btn_ReSendOTP.UseVisualStyleBackColor = true;
            btn_ReSendOTP.Click += btn_ReSendOTP_Click;
            // 
            // TimerReSend
            // 
            TimerReSend.Interval = 1000;
            TimerReSend.Tick += TimerReSend_Tick;
            // 
            // lb_Info
            // 
            lb_Info.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lb_Info.AutoSize = true;
            lb_Info.Font = new Font("Segoe UI", 10F);
            lb_Info.ForeColor = Color.FromArgb(15, 23, 42);
            lb_Info.Location = new Point(21, 117);
            lb_Info.Name = "lb_Info";
            lb_Info.Size = new Size(0, 19);
            lb_Info.TabIndex = 33;
            // 
            // VerityOTP
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(634, 391);
            Controls.Add(lb_Info);
            Controls.Add(btn_ReSendOTP);
            Controls.Add(btn_ConfirmOTP);
            Controls.Add(lb_OTP);
            Controls.Add(txt_OTP);
            Controls.Add(OTPtext);
            Name = "VerityOTP";
            Text = "VerityOTP";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Button btn_ConfirmOTP;
        private Label lb_OTP;
        private TextBox txt_OTP;
        private Label OTPtext;
        private Button btn_ReSendOTP;
        private System.Windows.Forms.Timer TimerReSend;
        private Label lb_Info;
    }
}