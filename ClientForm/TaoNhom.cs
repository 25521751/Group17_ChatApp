using ChatappZalu;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ClientForm
{
    // =====================================================================
    //  Form TẠO NHÓM: chỉ nhập tên nhóm + chọn bạn bè làm thành viên.
    //  (Avatar nhóm KHÔNG đặt ở đây.)
    //
    //  Dữ liệu nhận vào (từ GiaoDien):
    //    - username     : tài khoản đang đăng nhập (chỉ dùng để loại chính mình khỏi danh sách,
    //                     KHÔNG gửi lên API - server tự lấy người tạo nhóm từ token đăng nhập)
    //    - friends      : danh sách bạn bè để chọn thành viên
    //    - avatarCache  : cache avatar dùng chung với GiaoDien (key = AvatarPath)
    //
    //  Kết quả trả về:
    //    - DialogResult.OK + CreatedRoom (RoomDetailDto) khi tạo nhóm thành công.
    //
    //  Mỗi dòng bạn bè là một MoiUser:
    //    - Avatar của dòng   : LoadAvatarAsync(row.AvatarControl, user.AvatarPath)
    //    - Bấm nút Chọn      : MoiUser phát sự kiện DaChonThayDoi -> ChonThanhVien(...)
    //    - Nút xác nhận      : await TaoNhomAsync(txt_TenNhom.Text);
    // =====================================================================
    public partial class TaoNhom : Form
    {
        private readonly string username;
        private List<UserDto> friends;
        private readonly Dictionary<string, Image?> avatarCache;  // dùng chung với GiaoDien -> KHÔNG Dispose ảnh trong này
        private readonly HashSet<string> selectedMembers = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<MoiUser> rows = new();              // các dòng đang hiển thị (dùng khi tìm kiếm / lọc)
        private bool creating;

        /// <summary>Nhóm vừa tạo (có giá trị khi DialogResult == OK).</summary>
        public RoomDetailDto? CreatedRoom { get; private set; }

        public TaoNhom(string username, List<UserDto> friends, Dictionary<string, Image?> avatarCache)
        {
            InitializeComponent();

            this.username = username ?? "";
            this.avatarCache = avatarCache ?? new Dictionary<string, Image?>();
            this.friends = LocBanBe(friends);

            // Không gọi API trong constructor (constructor không await được).
            // Việc tải + vẽ danh sách làm trong sự kiện Load.
            // LƯU Ý: đừng gắn thêm TaoNhom_Load trong Designer nữa, nếu không hàm sẽ chạy 2 lần.
            Load += TaoNhom_Load;
        }

        private async void TaoNhom_Load(object? sender, EventArgs e)
        {
            await DamBaoDaTaiBanBeAsync();
            VeDanhSachBanBe();
        }

        // ================================================================ BẠN BÈ

        /// <summary>Bản sao danh sách, bỏ chính mình (phòng hờ).</summary>
        private List<UserDto> LocBanBe(IEnumerable<UserDto>? source) =>
            (source ?? Enumerable.Empty<UserDto>())
                .Where(f => !string.Equals(f.Username, username, StringComparison.OrdinalIgnoreCase))
                .ToList();

        /// <summary>
        /// Nếu GiaoDien chưa tải danh sách bạn (người dùng chưa mở tab Bạn bè) thì tự gọi API.
        /// </summary>
        public async Task DamBaoDaTaiBanBeAsync()
        {
            if (friends.Count > 0) return;
            try
            {
                friends = LocBanBe(await ApiClientManager.Api.GetFriendsAsync());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được danh sách bạn bè.\n" + ThongBaoLoi(ex),
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>Tạo mỗi người bạn một dòng MoiUser trong flp_DanhSachBanBe.</summary>
        private void VeDanhSachBanBe()
        {
            flp_DanhSachBanBe.SuspendLayout();

            foreach (UserDto user in friends)
            {
                var row = new MoiUser(user);
                row.Width = flp_DanhSachBanBe.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8;
                // Bấm nút Chọn trong MoiUser -> cập nhật danh sách thành viên của form
                row.DaChonThayDoi += (s, daChon) => ChonThanhVien(user.Username, daChon);

                rows.Add(row);
                flp_DanhSachBanBe.Controls.Add(row);

                // Tải avatar chạy nền, không chờ -> giao diện không bị đứng
                _ = LoadAvatarAsync(row.AvatarControl, user.AvatarPath);
            }

            flp_DanhSachBanBe.ResumeLayout();
        }
        private void LocDanhSachBanBe()
        {
            string keyword = txt_TimKiem.Text.Trim();
            flp_DanhSachBanBe.SuspendLayout();
            foreach (var row in rows)
            {
                row.Visible = keyword.Length == 0 || row.User.Username.Contains(keyword, StringComparison.CurrentCultureIgnoreCase)
                            || row.User.DisplayName.Contains(keyword, StringComparison.CurrentCultureIgnoreCase);
            }
            flp_DanhSachBanBe.ResumeLayout();
        }

        /// <summary>Chọn / bỏ chọn một người bạn làm thành viên.</summary>
        public void ChonThanhVien(string memberUsername, bool chon)
        {
            if (string.IsNullOrWhiteSpace(memberUsername)) return;
            if (chon) selectedMembers.Add(memberUsername);
            else selectedMembers.Remove(memberUsername);
            lb_Songuoi.Text = "Số người đã chọn: " + selectedMembers.Count.ToString();
        }

        /// <summary>
        /// Hiển thị avatar lên PictureBox được truyền vào (ví dụ row.AvatarControl của MoiUser).
        ///  - Có trong cache: gán luôn.
        ///  - Chưa có: tải từ server, lưu vào cache rồi gán.
        ///  - Không có AvatarPath / tải lỗi: giữ nguyên avatar chữ cái đầu.
        /// </summary>
        public async Task LoadAvatarAsync(PictureBox avatar, string? avatarPath)
        {
            if (avatar == null || string.IsNullOrWhiteSpace(avatarPath)) return;

            try
            {
                if (!avatarCache.TryGetValue(avatarPath, out Image? image))
                {
                    image = await ApiClientManager.Api.DownloadImageAsync(avatarPath);
                    // Lưu vào cache dùng chung (GiaoDien quản lý vòng đời ảnh) -> lần sau không phải tải lại
                    avatarCache[avatarPath] = image;
                }

                // Trong lúc chờ tải, form/dòng có thể đã bị đóng
                if (image == null || avatar.IsDisposed) return;

                avatar.SizeMode = PictureBoxSizeMode.StretchImage;
                avatar.Image = image;

                // Ẩn label chữ cái đầu (MoiUser thêm Label Dock = Fill vào trong Avatar, nó sẽ che mất ảnh)
                foreach (Control child in avatar.Controls)
                    child.Visible = false;
            }
            catch
            {
                // Giữ avatar chữ cái đầu nếu không tải được ảnh.
            }
        }

        // ================================================================ TẠO NHÓM

        /// <summary>
        /// Kiểm tra dữ liệu, gọi API tạo nhóm. Thành công: gán CreatedRoom, DialogResult = OK và đóng form.
        /// </summary>
        public async Task<bool> TaoNhomAsync(string tenNhom)
        {
            if (creating) return false;

            string roomName = (tenNhom ?? "").Trim();
            if (roomName.Length == 0 || roomName.Length > 100)
            {
                MessageBox.Show("Tên nhóm phải từ 1 đến 100 ký tự.", "Tạo nhóm", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (selectedMembers.Count == 0)
            {
                MessageBox.Show("Chọn ít nhất 1 người bạn để tạo nhóm.", "Tạo nhóm", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            creating = true;
            UseWaitCursor = true;
            try
            {
                CreatedRoom = await ApiClientManager.Api.CreateGroupAsync(roomName, selectedMembers.ToList());
                DialogResult = DialogResult.OK;   // ShowDialog sẽ trả về OK và tự đóng form
                Close();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ThongBaoLoi(ex), "Tạo nhóm thất bại", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            finally
            {
                creating = false;
                UseWaitCursor = false;
            }
        }

        private static string ThongBaoLoi(Exception ex)
        {
            if (ex is not ApiException api) return ex.Message;
            return api.Code switch
            {
                "INVALID_ROOM_NAME" => "Tên nhóm phải từ 1 đến 100 ký tự.",
                "NEED_MEMBERS" => "Chọn ít nhất 1 người bạn để tạo nhóm.",
                "NOT_FRIENDS" => api.Message,
                "CANNOT_CONNECT" or "TIMEOUT" => "Không kết nối được WebService.",
                _ when api.StatusCode == 401 => "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
                _ => api.Message
            };
        }

        private void txt_TimKiem_TextChanged(object sender, EventArgs e)
        {
            LocDanhSachBanBe();
        }

        private async void  btn_Tao_Click(object sender, EventArgs e)
        {
            await TaoNhomAsync(txt_TenNhom.Text);
        }
    }
}
