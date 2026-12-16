using System.Drawing.Drawing2D;

namespace ClientForm
{
    partial class MoiUser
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

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            Avatar = new PictureBox();
            Username = new Label();
            DisplayUsername = new Label();
            btn_Chon = new Button();
            ((System.ComponentModel.ISupportInitialize)Avatar).BeginInit();
            SuspendLayout();
            // 
            // Avatar
            // 
            Avatar.BackColor = SystemColors.ActiveCaption;
            Avatar.Location = new Point(20, 13);
            Avatar.Name = "Avatar";
            Avatar.Size = new Size(45, 45);
            Avatar.TabIndex = 0;
            Avatar.TabStop = false;
            // 
            // Username
            // 
            Username.AutoSize = true;
            Username.ForeColor = Color.FromArgb(100, 116, 139);
            Username.Location = new Point(87, 40);
            Username.Name = "Username";
            Username.Size = new Size(71, 15);
            Username.TabIndex = 5;
            Username.Text = "@Username";
            // 
            // DisplayUsername
            // 
            DisplayUsername.AutoSize = true;
            DisplayUsername.Font = new Font("Segoe UI", 12F);
            DisplayUsername.ForeColor = Color.FromArgb(15, 23, 42);
            DisplayUsername.Location = new Point(84, 13);
            DisplayUsername.Name = "DisplayUsername";
            DisplayUsername.Size = new Size(130, 21);
            DisplayUsername.TabIndex = 4;
            DisplayUsername.Text = "Displayusername";
            // 
            // btn_Chon
            // 
            btn_Chon.AutoEllipsis = true;
            btn_Chon.BackColor = Color.White;
            btn_Chon.FlatAppearance.BorderSize = 2;
            btn_Chon.Location = new Point(390, 20);
            btn_Chon.Name = "btn_Chon";
            btn_Chon.Size = new Size(80, 30);
            btn_Chon.TabIndex = 6;
            btn_Chon.Text = "Chọn";
            btn_Chon.UseVisualStyleBackColor = false;
            btn_Chon.Click += btn_Chon_Click;
            // 
            // MoiUser
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            Controls.Add(btn_Chon);
            Controls.Add(Username);
            Controls.Add(DisplayUsername);
            Controls.Add(Avatar);
            Name = "MoiUser";
            Size = new Size(508, 70);
            ((System.ComponentModel.ISupportInitialize)Avatar).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private PictureBox Avatar;
        private Label Username;
        private Label DisplayUsername;
        private Button btn_Chon;
    }
}
