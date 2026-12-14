using ChatappZalu;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ClientForm
{
    // =====================================================================
    //  TAB BẠN BÈ: danh sách bạn, tìm người để kết bạn, lời mời kết bạn.
    //  Cần có bạn bè thì mới nhắn tin riêng được (WebService trả NOT_FRIENDS nếu chưa là bạn).
    //
    //  Control có sẵn trong Designer:
    //    - flp_DanhSachban + txt_TimKiemBan : danh sách bạn / kết quả tìm kiếm
    //    - flp_LoiMoiKetBan                 : lời mời đã nhận và đã gửi
    //    - btn_ThemBanBe                    : đưa con trỏ vào ô tìm kiếm để tìm người mới
    // =====================================================================
    public partial class GiaoDien
    {
        private static readonly Font FontTieuMuc = new("Segoe UI", 11F, FontStyle.Bold);
        private static readonly Font FontNut = new("Segoe UI", 9.5F, FontStyle.Bold);

        private List<UserDto> friends = new();
        private readonly Dictionary<string, Image?> avatarCache = new(); // cache avatar của bạn bè và người dùng đã tìm kiếm, key = avatarpath
        private bool showingSearchResults;
        private bool loadingFriends;

        /// <summary>Gọi trong constructor GiaoDien, sau InitializeComponent().</summary>
        private void KhoiTaoBanBe() // Thiết lập FlowLayoutPanel, gán sự kiện cho ô txt_TimKiemBan và nút btn_ThemBanBe
        {
            foreach (var flp in new[] { flp_DanhSachban, flp_LoiMoiKetBan })
            {
                flp.FlowDirection = FlowDirection.TopDown;
                flp.WrapContents = false;
                flp.AutoScroll = true;
                flp.Padding = new Padding(16, 8, 16, 8);
            }

            txt_TimKiemBan.PlaceholderText = "Tìm trong danh sách bạn, hoặc nhập tên rồi nhấn Enter để tìm người mới";
            txt_TimKiemBan.TextChanged += txt_TimKiemBan_TextChanged;
            txt_TimKiemBan.KeyDown += txt_TimKiemBan_KeyDown;
            btn_ThemBanBe.Click += btn_ThemBanBe_Click;
        }

        // ================================================================ DANH SÁCH BẠN

        private async Task TaiDanhSachBanBeAsync()
        {
            if (loadingFriends) return; // tránh gọi API nhiều lần khi đang tải
            loadingFriends = true;
            try
            {
                friends = await ApiClientManager.Api.GetFriendsAsync();
                if (!showingSearchResults) VeDanhSachBanBe(); // chỉ vẽ lại danh sách bạn nếu đang xem danh sách bạn, không vẽ lại khi đang xem kết quả tìm kiếm
            }
            catch (Exception ex)
            {
                VeThongBao(flp_DanhSachban, "Không tải được danh sách bạn bè. " + ThongBaoLoi(ex));
            }
            finally
            {
                loadingFriends = false;
            }
        }

        private void VeDanhSachBanBe() // Vẽ danh sách bạn bè trong flp_DanhSachban, lọc theo từ khoá trong txt_TimKiemBan. Nếu không có bạn bè thì hiển thị ghi chú.
        {
            string keyword = txt_TimKiemBan.Text.Trim();
            var shown = friends
                .Where(f => keyword.Length == 0
                    || f.DisplayName.Contains(keyword, StringComparison.CurrentCultureIgnoreCase)
                    || f.Username.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                .ToList(); // danh sách bạn bè khớp với từ khoá, hoặc tất cả nếu không có từ khoá

            BatDauVe(flp_DanhSachban); // xóa hết các control cũ, gọi flp.SuspendLayout() để tránh vẽ nhiều lần
            flp_DanhSachban.Controls.Add(TaoTieuMuc(flp_DanhSachban, $"Bạn bè ({friends.Count})"));

            if (friends.Count == 0) // chưa có bạn bè thì hiển thị ghi chú
                flp_DanhSachban.Controls.Add(TaoGhiChu("Chưa có bạn bè. Nhập tên đăng nhập vào ô tìm kiếm rồi nhấn Enter để kết bạn."));
            else if (shown.Count == 0) // có bạn bè nhưng không có bạn nào khớp với từ khoá thì hiển thị ghi chú
                flp_DanhSachban.Controls.Add(TaoGhiChu("Không có bạn nào khớp. Nhấn Enter để tìm người mới với từ khoá này."));

            foreach (var friend in shown) // Bắt đầu vẽ từng dòng bạn bè, mỗi dòng có avatar, tên, trạng thái online/offline, nút nhắn tin và nút xoá bạn
            {
                string username = friend.Username;
                var row = TaoDongNguoiDung(flp_DanhSachban, friend, friend.IsOnline ? "Đang hoạt động" : "Ngoại tuyến", friend.IsOnline,
                    TaoNut("Nhắn tin", primary: true, () => MoChatRiengVoiBanAsync(username)),
                    TaoNut("Xoá bạn", primary: false, () => XoaBanAsync(friend)));
                flp_DanhSachban.Controls.Add(row); // thêm dòng bạn bè vào flp_DanhSachban
            }
            KetThucVe(flp_DanhSachban);
        }

        private async Task XoaBanAsync(UserDto friend) // Xoá bạn bè: hỏi xác nhận, gọi API, tải lại danh sách bạn bè
        {
            var confirm = MessageBox.Show($"Xoá {friend.DisplayName} khỏi danh sách bạn bè?", "Xoá bạn",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            await ThucHienAsync(() => ApiClientManager.Api.RemoveFriendAsync(friend.Username));
            await TaiDanhSachBanBeAsync();
        }

        private void txt_TimKiemBan_TextChanged(object? sender, EventArgs e)
        {
            // Đang xem kết quả tìm người mới mà xoá ô tìm kiếm: quay lại danh sách bạn.
            if (showingSearchResults && txt_TimKiemBan.Text.Trim().Length > 0) return;
            showingSearchResults = false;
            VeDanhSachBanBe();
        }

        private async void txt_TimKiemBan_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return; // nhấn Enter thì tìm người dùng mới
            e.SuppressKeyPress = true;
            await TimNguoiDungAsync();
        }


        private void btn_ThemBanBe_Click(object? sender, EventArgs e) // nhấn nút "Thêm bạn bè" thì chuyển sang tab danh sách bạn, xoá ô tìm kiếm, vẽ lại danh sách bạn bè
        {
            ChuyenPanelBanBe(pnl_DanhSachBan);
            ChonNutBanBe(btn_DanhSachBan);
            showingSearchResults = false;
            txt_TimKiemBan.Clear();
            VeDanhSachBanBe();
            flp_DanhSachban.Controls.Add(TaoGhiChu("Nhập tên đăng nhập hoặc tên hiển thị vào ô tìm kiếm rồi nhấn Enter."));
            txt_TimKiemBan.Focus();
        }

        // ================================================================ TÌM NGƯỜI ĐỂ KẾT BẠN

        /// <summary>GET /api/users/search?q= : mỗi kết quả kèm quan hệ FRIEND / SENT / RECEIVED / NONE.</summary>
        private async Task TimNguoiDungAsync() //Thực hiện khi nhấn Enter trong ô tìm kiếm
        {
            string keyword = txt_TimKiemBan.Text.Trim();
            if (keyword.Length == 0) return; // không tìm gì nếu ô tìm kiếm trống

            try
            {
                var results = await ApiClientManager.Api.SearchUsersAsync(keyword);
                showingSearchResults = true;
                BatDauVe(flp_DanhSachban);
                flp_DanhSachban.Controls.Add(TaoTieuMuc(flp_DanhSachban, $"Kết quả tìm \"{keyword}\" ({results.Count})"));
                if (results.Count == 0)
                    flp_DanhSachban.Controls.Add(TaoGhiChu("Không tìm thấy người dùng nào. Xoá ô tìm kiếm để quay lại danh sách bạn."));

                foreach (var result in results)
                {
                    var user = result.User;
                    string username = user.Username;
                    Panel row = result.Relation switch
                    {
                        "FRIEND" => TaoDongNguoiDung(flp_DanhSachban, user, "Đã là bạn bè", user.IsOnline,
                            TaoNut("Nhắn tin", true, () => MoChatRiengVoiBanAsync(username))), // nếu là bạn bè thì chỉ có nút nhắn tin
                        "SENT" => TaoDongNguoiDung(flp_DanhSachban, user, "Đã gửi lời mời, đang chờ đồng ý", false,
                            TaoNut("Huỷ lời mời", false, () => HanhDongTimKiemAsync(() => ApiClientManager.Api.RejectFriendAsync(username)))), // nếu đã gửi lời mời thì chỉ có nút huỷ lời mời
                        "RECEIVED" => TaoDongNguoiDung(flp_DanhSachban, user, "Đã gửi lời mời kết bạn cho bạn", false,
                            TaoNut("Đồng ý", true, () => HanhDongTimKiemAsync(() => ApiClientManager.Api.AcceptFriendAsync(username))),
                            TaoNut("Từ chối", false, () => HanhDongTimKiemAsync(() => ApiClientManager.Api.RejectFriendAsync(username)))), // nếu đã nhận lời mời thì có nút đồng ý và nút từ chối
                        "NONE" => TaoDongNguoiDung(flp_DanhSachban, user, "@" + user.Username, false,
                            TaoNut("Kết bạn", true, () => HanhDongTimKiemAsync(() => ApiClientManager.Api.SendFriendRequestAsync(username)))), // nếu chưa có quan hệ gì thì có nút kết bạn
                        _ => TaoDongNguoiDung(flp_DanhSachban, user, "@" + user.Username, false) // nếu quan hệ không xác định thì không có nút nào
                    };
                    flp_DanhSachban.Controls.Add(row);
                }
                KetThucVe(flp_DanhSachban);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ThongBaoLoi(ex), "Không tìm được người dùng", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>Thực hiện một thao tác kết bạn rồi tìm lại để cập nhật nút.</summary>
        private async Task HanhDongTimKiemAsync(Func<Task<ResultDto>> action) // Gọi API, báo lỗi nếu có. Nếu thành công thì tải lại danh sách bạn bè và tìm lại để cập nhật nút.
        {
            if (await ThucHienAsync(action))
            {
                await TaiDanhSachBanBeAsync();
                await TimNguoiDungAsync();
            }
        }

        // ================================================================ LỜI MỜI KẾT BẠN

        /// <summary>GET /api/friends/requests : lời mời đã nhận và đã gửi (đang chờ).</summary>
        private async Task TaiLoiMoiKetBanAsync()
        {
            try
            {
                var requests = await ApiClientManager.Api.GetFriendRequestsAsync();
                btn_LoiMoiKetBan.Text = requests.Received.Count > 0 ? $"Lời Mời ({requests.Received.Count})" : "Lời Mời";

                BatDauVe(flp_LoiMoiKetBan);
                flp_LoiMoiKetBan.Controls.Add(TaoTieuMuc(flp_LoiMoiKetBan, $"Lời mời đã nhận ({requests.Received.Count})"));
                if (requests.Received.Count == 0)
                    flp_LoiMoiKetBan.Controls.Add(TaoGhiChu("Không có lời mời nào."));
                foreach (var user in requests.Received)
                {
                    string username = user.Username;
                    flp_LoiMoiKetBan.Controls.Add(TaoDongNguoiDung(flp_LoiMoiKetBan, user, "@" + user.Username, false,
                        TaoNut("Đồng ý", true, () => HanhDongLoiMoiAsync(() => ApiClientManager.Api.AcceptFriendAsync(username))),
                        TaoNut("Từ chối", false, () => HanhDongLoiMoiAsync(() => ApiClientManager.Api.RejectFriendAsync(username)))));
                }

                flp_LoiMoiKetBan.Controls.Add(TaoTieuMuc(flp_LoiMoiKetBan, $"Lời mời đã gửi ({requests.Sent.Count})"));
                if (requests.Sent.Count == 0)
                    flp_LoiMoiKetBan.Controls.Add(TaoGhiChu("Bạn chưa gửi lời mời nào."));
                foreach (var user in requests.Sent)
                {
                    string username = user.Username;
                    flp_LoiMoiKetBan.Controls.Add(TaoDongNguoiDung(flp_LoiMoiKetBan, user, "Đang chờ đồng ý", false,
                        TaoNut("Huỷ lời mời", false, () => HanhDongLoiMoiAsync(() => ApiClientManager.Api.RejectFriendAsync(username)))));
                }
                KetThucVe(flp_LoiMoiKetBan);
            }
            catch (Exception ex)
            {
                VeThongBao(flp_LoiMoiKetBan, "Không tải được lời mời kết bạn. " + ThongBaoLoi(ex));
            }
        }

        private async Task HanhDongLoiMoiAsync(Func<Task<ResultDto>> action)
        {
            if (await ThucHienAsync(action))
            {
                await TaiLoiMoiKetBanAsync();
                await TaiDanhSachBanBeAsync();
            }
        }

        /// <summary>Gọi API, báo lỗi nếu có. Trả về true nếu thành công.</summary>
        private static async Task<bool> ThucHienAsync(Func<Task<ResultDto>> action)
        {
            try
            {
                var result = await action();
                if (result.Code == "FRIEND_ADDED")
                    MessageBox.Show(result.Message, "Zalu", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ThongBaoLoi(ex), "Zalu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        // ================================================================ VẼ CÁC CONTROL TRONG FLOWLAYOUTPANEL

        private static void BatDauVe(FlowLayoutPanel flp) // gọi flp.SuspendLayout() và xóa hết các control cũ trong flp
        {
            flp.SuspendLayout();
            while (flp.Controls.Count > 0)
                flp.Controls[0].Dispose();
        }

        private static void KetThucVe(FlowLayoutPanel flp) => flp.ResumeLayout();

        private static void VeThongBao(FlowLayoutPanel flp, string text)
        {
            BatDauVe(flp);
            flp.Controls.Add(TaoGhiChu(text));
            KetThucVe(flp);
        }

        private static int RowWidth(FlowLayoutPanel flp) =>
            Math.Max(360, flp.ClientSize.Width - flp.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 4);

        private static Label TaoTieuMuc(FlowLayoutPanel flp, string text) => new()
        {
            AutoSize = false,
            Size = new Size(RowWidth(flp), 30),
            Text = text,
            Font = FontTieuMuc,
            ForeColor = AppColors.TextPrimary,
            TextAlign = ContentAlignment.BottomLeft,
            Margin = new Padding(0, 10, 0, 4),
            UseMnemonic = false
        };

        private static Label TaoGhiChu(string text) => new()
        {
            AutoSize = true,
            MaximumSize = new Size(800, 0),
            Text = text,
            Font = FontTinCuoi,
            ForeColor = AppColors.TextSecondary,
            Margin = new Padding(0, 4, 0, 8),
            UseMnemonic = false
        };

        private static Button TaoNut(string text, bool primary, Func<Task> onClick)
        {
            var button = new Button
            {
                Text = text,
                Size = new Size(110, 36),
                FlatStyle = FlatStyle.Flat,
                Font = FontNut,
                BackColor = primary ? AppColors.Primary : AppColors.Surface,
                ForeColor = primary ? Color.White : AppColors.TextPrimary,
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };
            button.FlatAppearance.BorderSize = primary ? 0 : 1; // nút chính thì không có viền, nút phụ thì có viền
            button.FlatAppearance.BorderColor = AppColors.Border;
            button.Click += async (s, e) => // Thêm sự kiện Click cho nút, gọi onClick() và khoá nút trong lúc gọi API để tránh bấm 2 lần
            {
                // Khoá nút trong lúc gọi API để không bấm 2 lần.
                button.Enabled = false;
                try { await onClick(); }
                finally
                {
                    if (!button.IsDisposed)
                        button.Enabled = true;
                }// Nếu nút bị Dispose trong lúc gọi API (ví dụ vẽ lại danh sách bạn bè) thì không cần mở khoá nút nữa.
            };
            return button;
        }

        /// <summary>Một dòng người dùng: avatar tròn, tên, dòng phụ, các nút bên phải.</summary>
        private Panel TaoDongNguoiDung(FlowLayoutPanel flp, UserDto user, string subtitle, bool online, params Button[] buttons)
        {
            int width = RowWidth(flp);
            var row = new Panel
            {
                Size = new Size(width, 64),
                Margin = new Padding(0, 0, 0, 6),
                BackColor = AppColors.Surface,
                BorderStyle = BorderStyle.FixedSingle
            };

            var avatar = TaoAvatarTron(VietTat(user.DisplayName), MauAvatar(user.DisplayName), 44);
            avatar.Location = new Point(10, 9);
            row.Controls.Add(avatar);

            int buttonsWidth = buttons.Length * 118;
            row.Controls.Add(new Label  // tên hiển thị
            {
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                Text = user.DisplayName,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = AppColors.TextPrimary,
                Location = new Point(66, 9),
                Size = new Size(width - 66 - buttonsWidth - 12, 22)
            });
            row.Controls.Add(new Label // dòng phụ: trạng thái online/offline
            {
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                Text = subtitle,
                Font = new Font("Segoe UI", 9F),
                ForeColor = online ? AppColors.Online : AppColors.TextSecondary,
                Location = new Point(66, 33),
                Size = new Size(width - 66 - buttonsWidth - 12, 20)
            });
            // Xếp nút từ phải sang trái (dùng for ngược, không dùng Reverse() vì .NET 10 có thể hiểu nhầm thành Span.Reverse)
            int x = width - 12;
            for (int i = buttons.Length - 1; i >= 0; i--)
            {
                var button = buttons[i];
                x -= button.Width;
                button.Location = new Point(x, 13);
                row.Controls.Add(button);
                x -= 8;
            }
            if (!string.IsNullOrWhiteSpace(user.AvatarPath))
                _ = LoadAvatarAsync(avatar, row, avatar.Controls.OfType<Label>().FirstOrDefault(), user.AvatarPath, avatarCache); // tải avatar từ server nếu có
            avatar.Click += (s, e) =>
            {
                using var profileForm = new Profile(user.Username, avatar.Image);
                profileForm.ShowDialog();
            };
            var lb = avatar.Controls[0];
            lb.Click += (s, e) =>
            {
                using var profileForm = new Profile(user.Username, avatar.Image);
                profileForm.ShowDialog();
            };
            return row;
        }
        private async Task LoadAvatarAsync(PictureBox picture, Panel flow, Label? initials, string path, Dictionary<string, Image?> avatar)
        {
            if (initials != null) initials.Visible = false;
            try
            {
                if (!avatar.TryGetValue(path, out Image? image))
                {
                    image = await ApiClientManager.Api.DownloadImageAsync(path);
                    if(image == null) return;
                    if (flow.IsDisposed || picture.IsDisposed)
                    {
                        image.Dispose();
                        return;
                    }
                    avatar[path] = image;
                }

                if (!flow.IsDisposed && !picture.IsDisposed)
                {
                    picture.Image = image;
                }
            }
            catch
            {
                // Giữ avatar chữ cái nếu không tải được ảnh.
            }
        }
    }
}
