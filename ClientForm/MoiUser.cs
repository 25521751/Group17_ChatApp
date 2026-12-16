using ChatappZalu;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

namespace ClientForm
{
    public partial class MoiUser : UserControl
    {
        UserDto user { get; }
        bool DaChon;

        /// <summary>Người bạn mà dòng này đại diện.</summary>
        public UserDto User => user;

        /// <summary>PictureBox avatar của dòng, để form cha (TaoNhom) gán ảnh vào: LoadAvatarAsync(row.AvatarControl, ...).</summary>
        public PictureBox AvatarControl => Avatar;

        /// <summary>Báo ra ngoài khi bấm nút Chọn: true = vừa chọn, false = vừa bỏ chọn.</summary>
        public event EventHandler<bool>? DaChonThayDoi;
        private static readonly Color[] MauAvatarList =
        {
            Color.FromArgb(37, 99, 235), Color.FromArgb(13, 148, 136), Color.FromArgb(234, 88, 12),
            Color.FromArgb(147, 51, 234), Color.FromArgb(219, 39, 119), Color.FromArgb(71, 85, 105)
        };
        
        public MoiUser(UserDto User)
        {
            InitializeComponent();
            this.user = User;
            LoadMuc();

        }

        private void LoadMuc()
        {
            BoTron(Avatar);
            Avatar.BackColor = MauAvatar(user.Username);
            Avatar.Controls.Add(new Label
            {
                Text = VietTat(user.DisplayName),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            });
            DisplayUsername.Text = user.DisplayName;
            Username.Text = "@" + user.Username;
        }

        private void btn_Chon_Click(object sender, EventArgs e)
        {
            DatTrangThaiChon(!DaChon);
            DaChonThayDoi?.Invoke(this, DaChon);   // báo cho form cha (TaoNhom gọi ChonThanhVien)
        }

        /// <summary>Đổi trạng thái + giao diện nút Chọn (không phát sự kiện).</summary>
        public void DatTrangThaiChon(bool chon)
        {
            DaChon = chon;
            btn_Chon.Text = DaChon ? "Bỏ Chọn" : "Chọn";
            btn_Chon.BackColor = DaChon ? AppColors.Selected : AppColors.Background;
        }
        private void BoTron(Control control)
        {
            using var path = new GraphicsPath();
            path.AddEllipse(0, 0, control.Width, control.Height);
            control.Region = new Region(path);
        }
        private Color MauAvatar(string id)
        {
            int sum = 0;
            foreach (char c in id) sum += c;
            return MauAvatarList[sum % MauAvatarList.Length];
        }
        private string VietTat(string name)
        {
            string[] parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0].Substring(0, 1).ToUpperInvariant();
            return (parts[0].Substring(0, 1) + parts[^1].Substring(0, 1)).ToUpperInvariant();
        }
    }
}
