using ChatappZalu;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ClientForm
{
    // =====================================================================
    //  NHẮN TIN RIÊNG (chat 1-1) + DANH SÁCH TRÒ CHUYỆN
    //
    //  GiaoDien là "partial class": phần này nằm ở file riêng để không đụng vào
    //  code chat tổng trong GiaoDien.cs. Các control dùng ở đây đã có sẵn trong Designer:
    //    - flp_DanhSachChat : danh sách trò chuyện bên trái (Nhóm chat tổng + chat riêng + nhóm)
    //    - pnl_HoiThoaiCaNhan: khung chat riêng (flp_TinNhanCaNhan, txt_NoiDung, btn_Gui, btn_DinhKem)
    //
    //  Luồng:
    //    Bạn bè → "Nhắn tin"  → POST /api/rooms/private/{username} (tạo hoặc mở phòng PRIVATE_a_b)
    //    Bấm 1 cuộc trò chuyện → GET  /api/rooms/{roomId} + GET /api/rooms/{roomId}/messages
    //    Nhận tin mới          → privateChatTimer 2 giây gọi GET .../messages?afterId=<id tin cuối>
    //    Danh sách trò chuyện  → roomListTimer 5 giây gọi GET /api/rooms (tin cuối, Online, chưa đọc)
    // =====================================================================
    public partial class GiaoDien
    {
        // Font dùng chung (static, không Dispose) để Label không bao giờ giữ font đã bị giải phóng.
        private static readonly Font FontTenPhong = new("Segoe UI", 10.5F, FontStyle.Bold);
        private static readonly Font FontTinCuoi = new("Segoe UI", 9F);
        private static readonly Font FontTinCuoiChuaDoc = new("Segoe UI", 9F, FontStyle.Bold);
        private static readonly Font FontAvatar = new("Segoe UI", 10F, FontStyle.Bold);

        private static readonly Color[] MauAvatarList =
        {
            Color.FromArgb(37, 99, 235), Color.FromArgb(13, 148, 136), Color.FromArgb(234, 88, 12),
            Color.FromArgb(147, 51, 234), Color.FromArgb(219, 39, 119), Color.FromArgb(71, 85, 105)
        };

        private readonly System.Windows.Forms.Timer roomListTimer = new() { Interval = 5000 };
        private readonly System.Windows.Forms.Timer privateChatTimer = new() { Interval = 2000 };

        private TinNhanChat privateChat = null!;    // phụ trách quản lý khung chat riêng (flp_TinNhanCaNhan) và hiển thị tin nhắn
        private readonly Dictionary<string, string?> privateMemberAvatarPaths = new(StringComparer.OrdinalIgnoreCase);

        // Lần cuối mình đã xem mỗi phòng (theo LastMessageAt) - dùng để in đậm phòng có tin chưa đọc.
        private readonly Dictionary<string, DateTime?> lastSeenByRoom = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Image> AvatarRoom = new();
        private List<RoomDto> rooms = new();
        private string? currentPrivateRoomId;     // RoomId của phòng đang mở trong khung chat riêng; nếu null nghĩa là đang mở Nhóm chat tổng.
        private int roomOpenVersion;              // tăng mỗi lần đổi phòng, để bỏ kết quả của phòng cũ trả về muộn
        private bool roomsLoadedOnce; // Gọi VeDanhSachTroChuyen() lần đầu tiên thì coi như đã đọc hết, các lần sau thì phòng mới xuất hiện là chưa đọc.
        private bool loadingRooms; // tránh trường hợp timer 5 giây chạy lại khi chưa xong
        private bool pollingPrivate; // tránh trường hợp timer 2 giây chạy lại khi chưa xong
        private bool sendingPrivate; // tránh gửi tin nhắn trùng khi bấm nút Gửi nhiều lần
        private string renderedRoomListKey = "";
        private Label headerAvatarInitials = null!;
        private Image? headerAvatarImage;
        private RoomDetailDto? currentRoomDetail;
        private ContextMenuStrip? groupMenu;
        private readonly Button btn_MenuNhom = new()
        {
            Text = "⋯", Font = new Font("Segoe UI", 18F), FlatStyle = FlatStyle.Flat,
            Size = new Size(42, 42), Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(565, 10), Visible = false, TabStop = false
        };

        /// <summary>Gọi trong constructor GiaoDien, sau InitializeComponent().</summary>
        private void KhoiTaoNhanTinRieng()
        {
            privateChat = new TinNhanChat(flp_TinNhanCaNhan, privateMemberAvatarPaths);

            roomListTimer.Tick += roomListTimer_Tick; // 5 giây tải lại danh sách trò chuyện
            privateChatTimer.Tick += privateChatTimer_Tick; // 2 giây tải tin nhắn mới của phòng đang mở

            btn_Gui.Click += btn_Gui_Click;
            btn_DinhKem.Click += btn_DinhKem_Click;
            txt_NoiDung.KeyDown += txt_NoiDung_KeyDown;
            txt_TimKiem.TextChanged += (s, e) => VeDanhSachTroChuyen();
            flp_DanhSachChat.SizeChanged += (s, e) => VeDanhSachTroChuyen(force: true);

            btn_GoiThoai.Visible = false;   // chưa có chức năng gọi thoại
            btn_MenuNhom.FlatAppearance.BorderSize = 0;
            btn_MenuNhom.Click += (_, _) => MoMenuNhom();
            pnl_ChatHeaderUser.Controls.Add(btn_MenuNhom);
            btn_MenuNhom.BringToFront();

            // Ảnh đại diện tròn ở đầu khung chat riêng; chưa có ảnh thì hiện chữ cái viết tắt.
            BoTron(pic_Avatar);
            pic_Avatar.SizeMode = PictureBoxSizeMode.Zoom;
            headerAvatarInitials = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = FontAvatar,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };
            pic_Avatar.Controls.Add(headerAvatarInitials);
        }

        /// <summary>Gọi khi đóng form: dừng timer, giải phóng ảnh.</summary>
        private void DungNhanTinRieng()
        {
            roomListTimer.Stop();
            privateChatTimer.Stop();
            roomListTimer.Dispose();
            privateChatTimer.Dispose();
            privateChat.Dispose();
            headerAvatarImage?.Dispose();
            groupMenu?.Dispose();
        }

        // ================================================================ DANH SÁCH TRÒ CHUYỆN

        private async void roomListTimer_Tick(object? sender, EventArgs e) // 5 giây tải lại danh sách trò chuyện
        {
            if (pnl_Chat.Visible)
                await TaiDanhSachTroChuyenAsync(showError: false);
        }

        /// <summary>GET /api/rooms rồi vẽ lại danh sách bên trái.</summary>
        private async Task TaiDanhSachTroChuyenAsync(bool showError = true)
        {
            if (loadingRooms) return; // tránh trường hợp timer 5 giây chạy lại khi chưa xong
            loadingRooms = true;
            try
            {
                var list = await ApiClientManager.Api.GetRoomsAsync();

                foreach (var room in list)
                {
                    if (!lastSeenByRoom.ContainsKey(room.RoomId)) // lần đầu tiên thấy phòng này
                        // Lần tải đầu: coi như đã đọc hết. Phòng mới xuất hiện sau đó (người khác nhắn cho mình): chưa đọc.
                        lastSeenByRoom[room.RoomId] = roomsLoadedOnce ? null : room.LastMessageAt;
                }

                // Phòng đang mở thì luôn là đã đọc.
                string openId = currentPrivateRoomId ?? GlobalRoomId;
                var openRoom = list.FirstOrDefault(r => r.RoomId == openId);
                if (openRoom != null) lastSeenByRoom[openId] = openRoom.LastMessageAt;

                rooms = list;
                roomsLoadedOnce = true; // đã tải xong ít nhất 1 lần, các phòng mới xuất hiện sau đó sẽ là chưa đọc.
                VeDanhSachTroChuyen();
                CapNhatTrangThaiOnlinePhongRieng();
            }
            catch (ApiException ex) when (ex.StatusCode == 401)
            {
                roomListTimer.Stop();
            }
            catch (Exception ex)
            {
                if (showError)
                    MessageBox.Show("Không tải được danh sách trò chuyện.\n" + ex.Message, "Zalu",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                loadingRooms = false;
            }
        }

        /// <summary>Vẽ danh sách trò chuyện; chỉ vẽ lại khi dữ liệu đổi, để không nhấp nháy và không mất vị trí cuộn.</summary>
        private void VeDanhSachTroChuyen(bool force = false)
        {
            string keyword = txt_TimKiem.Text.Trim();
            string openId = currentPrivateRoomId ?? GlobalRoomId; // phòng đang mở (null = Nhóm chat tổng)
            var shown = rooms
                .Where(r => keyword.Length == 0 || r.RoomName.Contains(keyword, StringComparison.CurrentCultureIgnoreCase))
                .ToList();

            string key = keyword + "|" + openId + "|" + flp_DanhSachChat.ClientSize.Width + "|" + string.Join(";",
                shown.Select(r => $"{r.RoomId},{r.RoomName},{r.LastMessageAt:O},{r.LastMessage},{r.OtherIsOnline},{LaChuaDoc(r)}")); // key gồm từ khóa tìm kiếm, phòng đang mở, chiều rộng control, và thông tin các phòng hiển thị
            if (!force && key == renderedRoomListKey) return; // key không thay đổi, không cần vẽ lại
            renderedRoomListKey = key; // cập nhật key mới

            flp_DanhSachChat.SuspendLayout();
            while (flp_DanhSachChat.Controls.Count > 0)
                flp_DanhSachChat.Controls[0].Dispose();   // Dispose để không rò rỉ control cũ

            int width = Math.Max(200, flp_DanhSachChat.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 6);
            foreach (var room in shown)
                flp_DanhSachChat.Controls.Add(TaoMucTroChuyen(room, width, room.RoomId == openId));

            if (shown.Count == 0 && roomsLoadedOnce)
            {
                flp_DanhSachChat.Controls.Add(new Label
                {
                    AutoSize = true,
                    Text = keyword.Length > 0 ? "Không tìm thấy cuộc trò chuyện." : "Chưa có cuộc trò chuyện.",
                    Font = FontTinCuoi,
                    ForeColor = AppColors.TextSecondary,
                    Margin = new Padding(12)
                });
            }
            flp_DanhSachChat.ResumeLayout();
        }

        /// <summary>Một dòng trong danh sách: avatar, tên, tin cuối, giờ, chấm Online.</summary>
        private Panel TaoMucTroChuyen(RoomDto room, int width, bool selected)
        {
            bool unread = LaChuaDoc(room);
            var item = new Panel
            {
                Width = width,
                Height = 64,
                Margin = new Padding(2, 1, 2, 1),
                BackColor = selected ? AppColors.Selected : AppColors.Surface,
                Cursor = Cursors.Hand
            };

            var avatar = TaoAvatarTron(VietTat(room.RoomName), MauAvatar(room.RoomName), 44);
            avatar.Location = new Point(10, 10);
            item.Controls.Add(avatar);
            if (!string.IsNullOrWhiteSpace(room.AvatarPath))
                _ = LoadAvatarAsync(avatar, item, avatar.Controls.OfType<Label>().FirstOrDefault(), room.AvatarPath, AvatarRoom);
            if (room.RoomType == "Private" && room.OtherIsOnline == true)
            {
                var dot = new Panel { Size = new Size(12, 12), Location = new Point(43, 42), BackColor = AppColors.Online };
                BoTron(dot);
                item.Controls.Add(dot);
                dot.BringToFront();
            }

            var lbTime = new Label // giờ tin cuối
            {
                AutoSize = false,
                Text = DinhDangThoiGian(room.LastMessageAt),
                Font = FontTinCuoi,
                ForeColor = unread ? AppColors.Primary : AppColors.TextSecondary,
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(width - 66, 10),
                Size = new Size(58, 22)
            };
            var lbName = new Label //(Phía server trong RoomsController.cs đã dùng CASE trong SQL để quyết định sẵn giá trị trả về cho RoomDto.RoomName)
            {
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                Text = room.RoomName, // tên phòng hoặc tên người kia nếu là chat riêng
                Font = FontTenPhong,
                ForeColor = AppColors.TextPrimary,
                Location = new Point(64, 10),
                Size = new Size(width - 64 - 70, 22)
            };
            var lbLast = new Label // tin cuối
            {
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                Text = MoTaTinCuoi(room), // Xác định xem tin cuối là của mình hay người khác để thêm "Bạn: " hay tên người gửi
                Font = unread ? FontTinCuoiChuaDoc : FontTinCuoi,
                ForeColor = unread ? AppColors.TextPrimary : AppColors.TextSecondary,
                Location = new Point(64, 34),
                Size = new Size(width - 64 - 12, 20)
            };
            item.Controls.Add(lbTime);
            item.Controls.Add(lbName);
            item.Controls.Add(lbLast);

            // Bấm vào bất kỳ chỗ nào trên dòng đều mở cuộc trò chuyện.
            string roomId = room.RoomId;
            async void open(object? s, EventArgs e) => await MoPhongAsync(roomId);
            item.Click += open;
            foreach (Control child in item.Controls)
                child.Click += open;

            return item;
        }

        private bool LaChuaDoc(RoomDto room)
        {
            if (room.LastMessageAt == null) return false;
            if (room.RoomId == (currentPrivateRoomId ?? GlobalRoomId)) return false;
            if (!lastSeenByRoom.TryGetValue(room.RoomId, out var seen) || seen == null) return true;// chưa xem lần nào
            return room.LastMessageAt > seen; // có tin mới hơn lần xem cuối
        }

        private string MoTaTinCuoi(RoomDto room)
        {
            if (room.LastMessage == null)
                return room.RoomType == "Private" ? "Hãy gửi lời chào!" : room.MemberCount + " thành viên";

            bool fromMe = string.Equals(room.LastSender, ApiClientManager.Api.DisplayName, StringComparison.Ordinal); // so sánh chính xác, không ignore case vì có thể trùng tên nhưng khác chữ hoa chữ thường
            if (fromMe) return "Bạn: " + room.LastMessage;
            if (room.RoomType == "Private" || string.IsNullOrEmpty(room.LastSender)) return room.LastMessage;
            return room.LastSender + ": " + room.LastMessage;
        }

        // Thời gian SQL Server trả về đã là giờ máy chủ (không kèm múi giờ), nên KHÔNG gọi ToLocalTime().
        private static string DinhDangThoiGian(DateTime? time)
        {
            if (time == null) return "";
            var t = time.Value;
            if (t.Date == DateTime.Today) return t.ToString("HH:mm");
            if (t.Date == DateTime.Today.AddDays(-1)) return "Hôm qua";
            return t.ToString("dd/MM");
        }

        // ================================================================ MỞ PHÒNG

        private async Task MoPhongAsync(string roomId) // bấm vào một phòng trong danh sách trò chuyện
        {
            if (roomId == GlobalRoomId)
                await MoChatTongAsync();
            else if (roomId != currentPrivateRoomId || !pnl_HoiThoaiCaNhan.Visible)
                await MoChatRiengAsync(roomId);
        }

        /// <summary>Quay lại Nhóm chat tổng (khung chat cũ trong GiaoDien.cs).</summary>
        private async Task MoChatTongAsync()
        {
            roomOpenVersion++;
            privateChatTimer.Stop();
            currentPrivateRoomId = null;
            currentRoomDetail = null;
            btn_MenuNhom.Visible = false;

            pnl_HoiThoaiCaNhan.Visible = false;
            pnl_HoiThoaiNhom.Visible = true;
            btn_Nhom.BackColor = AppColors.Selected;
            DanhDauDaDoc(GlobalRoomId);
            VeDanhSachTroChuyen();

            if (!globalChatLoaded)
                await LoadGlobalChatAsync();
            if (globalChatLoaded && pnl_Chat.Visible)
                globalChatTimer.Start();
        }

        /// <summary>Mở một phòng chat riêng (hoặc nhóm) trong khung pnl_HoiThoaiCaNhan.</summary>
        private async Task MoChatRiengAsync(string roomId)
        {
            int version = ++roomOpenVersion;
            globalChatTimer.Stop();
            privateChatTimer.Stop();
            currentPrivateRoomId = roomId;
            currentRoomDetail = null;
            btn_MenuNhom.Visible = false;

            pnl_HoiThoaiNhom.Visible = false;
            pnl_HoiThoaiCaNhan.Visible = true;
            btn_Nhom.BackColor = Color.Transparent;
            DanhDauDaDoc(roomId);
            VeDanhSachTroChuyen();

            var cached = rooms.FirstOrDefault(r => r.RoomId == roomId);
            lb_TenUser.Text = cached?.RoomName ?? "Đang tải...";
            lb_TrangThaiOnline.Text = "";
            DatAvatarTieuDe(cached?.RoomName ?? "", null);
            XoaKhungChatRieng();
            privateChat.ShowNotice("Đang tải tin nhắn...");
            DatTrangThaiONhap(false);

            try
            {
                var room = await ApiClientManager.Api.GetRoomAsync(roomId);
                var messages = await ApiClientManager.Api.GetLatestMessagesAsync(roomId);
                if (version != roomOpenVersion) return;   // người dùng đã bấm sang phòng khác trong lúc chờ

                privateMemberAvatarPaths.Clear();
                foreach (var member in room.Members)
                    privateMemberAvatarPaths[member.Username] = member.AvatarPath; // để hiển thị avatar trong khung chat riêng

                HienThiTieuDePhong(room); // tên, chấm Online, avatar
                currentRoomDetail = room;
                btn_MenuNhom.Visible = room.RoomType == "Group";
                btn_MenuNhom.Enabled = btn_MenuNhom.Visible;
                XoaKhungChatRieng(); // xoá tin cũ (Dispose control cũ) trước khi thêm tin mới
                foreach (var message in messages)
                    privateChat.AddMessage(message);
                if (messages.Count == 0)
                    privateChat.ShowNotice(room.RoomType == "Private"
                        ? "Chưa có tin nhắn. Hãy gửi lời chào tới " + lb_TenUser.Text + "!"
                        : "Chưa có tin nhắn.");

                DatTrangThaiONhap(true);
                txt_NoiDung.PlaceholderText = "Nhắn tin tới " + lb_TenUser.Text + " (Enter để gửi, Shift+Enter xuống dòng)";
                txt_NoiDung.Focus();
                privateChatTimer.Start();
            }
            catch (Exception ex)
            {
                if (version != roomOpenVersion) return;
                XoaKhungChatRieng();
                privateChat.ShowNotice("Không tải được cuộc trò chuyện. " + ThongBaoLoi(ex));
            }
        }

        /// <summary>Từ tab Bạn bè: mở (hoặc tạo) phòng chat riêng với một người bạn rồi chuyển sang tab Tin nhắn.</summary>
        private async Task MoChatRiengVoiBanAsync(string username)
        {
            try
            {
                var room = await ApiClientManager.Api.OpenPrivateRoomAsync(username);

                ChonNutMenu(btn_Chat);
                ChuyenPanelMenu(pnl_Chat);
                await TaiDanhSachTroChuyenAsync(showError: false);
                roomListTimer.Start();
                await MoChatRiengAsync(room.RoomId);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ThongBaoLoi(ex), "Không mở được cuộc trò chuyện", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        /// Mở form TaoNhom. Gọi từ sự kiện Click của nút "Tạo nhóm":
        ///     private async void btn_TaoNhom_Click(object sender, EventArgs e) => await MoFormTaoNhomAsync();
        /// Tạo xong: làm mới danh sách trò chuyện và mở luôn nhóm vừa tạo.
        /// </summary>
        private async Task MoFormTaoNhomAsync()
        {
            string username = ApiClientManager.Api.Username ?? "";
            using var form = new TaoNhom(username, friends.ToList(), avatarCache);
            if (form.ShowDialog(this) != DialogResult.OK || form.CreatedRoom == null)
                return;

            ChonNutMenu(btn_Chat);
            ChuyenPanelMenu(pnl_Chat);
            await TaiDanhSachTroChuyenAsync(showError: false);
            roomListTimer.Start();
            await MoChatRiengAsync(form.CreatedRoom.RoomId);
        }

        private void HienThiTieuDePhong(RoomDetailDto room)
        {
            if (room.RoomType == "Private") // Hiển thị tên người kia và chấm Online, còn nhóm thì chỉ hiện tên nhóm và số thành viên
            {
                var other = room.Members.FirstOrDefault(m =>
                    !string.Equals(m.Username, ApiClientManager.Api.Username, StringComparison.OrdinalIgnoreCase));
                lb_TenUser.Text = other?.DisplayName ?? room.RoomName;
                HienThiOnline(other?.IsOnline == true);
                DatAvatarTieuDe(lb_TenUser.Text, other?.AvatarPath);
            }
            else
            {
                lb_TenUser.Text = room.RoomName;
                lb_TrangThaiOnline.ForeColor = AppColors.TextSecondary;
                lb_TrangThaiOnline.Text = room.Members.Count + " thành viên";
                DatAvatarTieuDe(room.RoomName, room.AvatarPath);
            }
        }

        private void MoMenuNhom()
        {
            var room = currentRoomDetail;
            if (room?.RoomType != "Group") return;
            // Giữ menu sống theo Form. Dispose ngay trong sự kiện Closed có thể đụng
            // vào luồng đóng menu nội bộ của WinForms và làm lỗi giao diện.
            groupMenu ??= new ContextMenuStrip();
            var menu = groupMenu;
            menu.Items.Clear();
            var customize = new ToolStripMenuItem("Tùy chỉnh nhóm");
            var members = new ToolStripMenuItem("Quản lý thành viên");
            var rename = new ToolStripMenuItem("Đổi tên nhóm", null, async (_, _) => await DoiTenNhomAsync());
            var avatar = new ToolStripMenuItem("Đổi hình nhóm", null, async (_, _) => await DoiAnhNhomAsync());
            var add = new ToolStripMenuItem("Thêm thành viên", null, async (_, _) => await ThemThanhVienAsync());
            var remove = new ToolStripMenuItem("Xóa thành viên", null, async (_, _) => await XoaThanhVienAsync());
            customize.DropDownItems.Add(avatar);
            customize.DropDownItems.Add(rename);
            members.DropDownItems.Add(add);
            members.DropDownItems.Add(remove);
            if (!room.IAmAdmin) { customize.Enabled = false; members.Enabled = false; }
            menu.Items.Add(customize);
            menu.Items.Add(members);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Rời nhóm", null, async (_, _) => await RoiHoacXoaNhomAsync(false)));
            if (room.IAmAdmin)
                menu.Items.Add(new ToolStripMenuItem("Xóa nhóm", null, async (_, _) => await RoiHoacXoaNhomAsync(true)));
            menu.Show(btn_MenuNhom, new Point(0, btn_MenuNhom.Height));
        }

        private async Task DoiTenNhomAsync()
        {
            if (currentRoomDetail == null) return;
            string? name = NhapNoiDung("Đổi tên nhóm", "Tên nhóm mới:", currentRoomDetail.RoomName);
            if (name == null) return;
            await CapNhatNhomAsync(() => ApiClientManager.Api.RenameGroupAsync(currentRoomDetail.RoomId, name));
        }

        private async Task DoiAnhNhomAsync()
        {
            if (currentRoomDetail == null) return;
            using var dialog = new OpenFileDialog { Title = "Chọn hình nhóm", Filter = "Ảnh (*.jpg;*.jpeg;*.png;*.gif)|*.jpg;*.jpeg;*.png;*.gif" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            await CapNhatNhomAsync(() => ApiClientManager.Api.UploadRoomAvatarAsync(currentRoomDetail.RoomId, dialog.FileName));
        }

        private async Task ThemThanhVienAsync()
        {
            if (currentRoomDetail == null) return;
            try
            {
                var friends = await ApiClientManager.Api.GetFriendsAsync();
                var candidates = friends.Where(f => !currentRoomDetail.Members.Any(m => m.Username.Equals(f.Username, StringComparison.OrdinalIgnoreCase))).ToList();
                string? username = ChonNguoiDung("Thêm thành viên", candidates.Select(f => (f.Username, f.DisplayName)).ToList());
                if (username != null) await CapNhatNhomAsync(() => ApiClientManager.Api.AddMemberAsync(currentRoomDetail.RoomId, username));
            }
            catch (Exception ex) { BaoLoiNhom(ex); }
        }

        private async Task XoaThanhVienAsync()
        {
            if (currentRoomDetail == null) return;
            var candidates = currentRoomDetail.Members.Where(m => !m.Username.Equals(ApiClientManager.Api.Username, StringComparison.OrdinalIgnoreCase))
                .Select(m => (m.Username, m.DisplayName)).ToList();
            string? username = ChonNguoiDung("Xóa thành viên", candidates);
            if (username == null) return;
            if (MessageBox.Show($"Xóa {username} khỏi nhóm?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            await CapNhatNhomAsync(() => ApiClientManager.Api.RemoveMemberAsync(currentRoomDetail.RoomId, username));
        }

        private async Task CapNhatNhomAsync(Func<Task<RoomDetailDto>> action)
        {
            try
            {
                var room = await action();
                if (currentPrivateRoomId != room.RoomId) return;
                currentRoomDetail = room;
                HienThiTieuDePhong(room);
                // Hiện ngay sự kiện vừa thực hiện; những người đang mở nhóm vẫn nhận qua polling.
                var newMessages = await ApiClientManager.Api.GetNewMessagesAsync(room.RoomId, privateChat.LastMessageId);
                foreach (var message in newMessages)
                    privateChat.AddMessage(message);
                await TaiDanhSachTroChuyenAsync(false);
            }
            catch (Exception ex) { BaoLoiNhom(ex); }
        }

        private async Task RoiHoacXoaNhomAsync(bool delete)
        {
            var room = currentRoomDetail;
            if (room == null) return;
            string action = delete ? "xóa vĩnh viễn nhóm và toàn bộ tin nhắn" : "rời khỏi nhóm";
            if (MessageBox.Show($"Bạn có chắc muốn {action} ‘{room.RoomName}’?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                if (delete) await ApiClientManager.Api.DeleteGroupAsync(room.RoomId);
                else await ApiClientManager.Api.LeaveGroupAsync(room.RoomId);
                privateChatTimer.Stop();
                currentPrivateRoomId = null;
                currentRoomDetail = null;
                btn_MenuNhom.Visible = false;
                await TaiDanhSachTroChuyenAsync(false);
                await MoChatTongAsync();
            }
            catch (Exception ex) { BaoLoiNhom(ex); }
        }

        private void BaoLoiNhom(Exception ex) => MessageBox.Show(ThongBaoLoi(ex), "Thao tác nhóm thất bại", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        private static string? NhapNoiDung(string title, string prompt, string initial)
        {
            using var form = new Form { Text = title, FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(340, 115), MinimizeBox = false, MaximizeBox = false };
            var label = new Label { Text = prompt, AutoSize = true, Location = new Point(12, 12) };
            var box = new TextBox { Text = initial, Location = new Point(12, 38), Width = 315, MaxLength = 100 };
            var ok = new Button { Text = "Lưu", DialogResult = DialogResult.OK, Location = new Point(170, 75), Width = 75 };
            var cancel = new Button { Text = "Hủy", DialogResult = DialogResult.Cancel, Location = new Point(252, 75), Width = 75 };
            form.Controls.AddRange(new Control[] { label, box, ok, cancel }); form.AcceptButton = ok; form.CancelButton = cancel;
            return form.ShowDialog() == DialogResult.OK && box.Text.Trim().Length > 0 ? box.Text.Trim() : null;
        }

        private string? ChonNguoiDung(string title, List<(string Username, string DisplayName)> users)
        {
            if (users.Count == 0) { MessageBox.Show("Không có thành viên phù hợp.", title); return null; }
            using var form = new Form { Text = title, FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(340, 330), MinimizeBox = false, MaximizeBox = false };
            var list = new ListBox { Location = new Point(12, 12), Size = new Size(315, 260), DisplayMember = "Display" };
            foreach (var user in users) list.Items.Add(new UserChoice(user.Username, $"{user.DisplayName} (@{user.Username})"));
            var ok = new Button { Text = "Chọn", DialogResult = DialogResult.OK, Location = new Point(170, 285), Width = 75 };
            var cancel = new Button { Text = "Hủy", DialogResult = DialogResult.Cancel, Location = new Point(252, 285), Width = 75 };
            form.Controls.AddRange(new Control[] { list, ok, cancel }); form.AcceptButton = ok; form.CancelButton = cancel;
            return form.ShowDialog(this) == DialogResult.OK && list.SelectedItem is UserChoice choice ? choice.Username : null;
        }

        private sealed record UserChoice(string Username, string Display) { public override string ToString() => Display; }

        private void HienThiOnline(bool online)
        {
            lb_TrangThaiOnline.Text = online ? "Đang hoạt động" : "Ngoại tuyến";
            lb_TrangThaiOnline.ForeColor = online ? AppColors.Online : AppColors.TextSecondary;
        }

        /// <summary>Danh sách phòng tải lại 5 giây/lần nên cập nhật luôn chấm Online của người đang chat.</summary>
        private void CapNhatTrangThaiOnlinePhongRieng()
        {
            if (currentPrivateRoomId == null) return;
            var room = rooms.FirstOrDefault(r => r.RoomId == currentPrivateRoomId);
            if (room?.RoomType == "Private" && room.OtherIsOnline != null)
                HienThiOnline(room.OtherIsOnline.Value);
        }

        private void DatAvatarTieuDe(string name, string? avatarPath)
        {
            pic_Avatar.BackColor = MauAvatar(name);
            pic_Avatar.Image = null;
            headerAvatarImage?.Dispose();
            headerAvatarImage = null;
            headerAvatarInitials.Text = VietTat(name);
            headerAvatarInitials.Visible = true;
            if (!string.IsNullOrWhiteSpace(avatarPath))
                _ = TaiAvatarTieuDeAsync(avatarPath, roomOpenVersion);
        }

        private async Task TaiAvatarTieuDeAsync(string avatarPath, int version)
        {
            try
            {
                var image = await ApiClientManager.Api.DownloadImageAsync(avatarPath);
                if (version != roomOpenVersion || IsDisposed)
                {
                    image.Dispose();
                    return;
                }
                headerAvatarImage = image;
                pic_Avatar.Image = image;
                pic_Avatar.SizeMode = PictureBoxSizeMode.StretchImage;
                headerAvatarInitials.Visible = false;
            }
            catch
            {
                // không tải được ảnh thì giữ chữ cái viết tắt
            }
        }

        private void DanhDauDaDoc(string roomId)
        {
            var room = rooms.FirstOrDefault(r => r.RoomId == roomId);
            if (room != null) lastSeenByRoom[roomId] = room.LastMessageAt;
        }

        // ================================================================ NHẬN / GỬI TIN

        private async void privateChatTimer_Tick(object? sender, EventArgs e)
        {
            string? roomId = currentPrivateRoomId;
            if (pollingPrivate || roomId == null || !pnl_Chat.Visible)
                return;

            pollingPrivate = true;
            int version = roomOpenVersion;
            try
            {
                var messages = await ApiClientManager.Api.GetNewMessagesAsync(roomId, privateChat.LastMessageId);
                if (version != roomOpenVersion) return;
                foreach (var message in messages)
                    privateChat.AddMessage(message);
            }
            catch (ApiException ex) when (ex.StatusCode == 401)
            {
                privateChatTimer.Stop();
                roomListTimer.Stop();
                MessageBox.Show("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.", "Phiên hết hạn",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (ApiException ex) when (ex.StatusCode == 403 || ex.StatusCode == 404)
            {
                // Bị xoá khỏi nhóm / phòng không còn
                privateChatTimer.Stop();
                privateChat.ShowNotice("Bạn không còn ở trong cuộc trò chuyện này.");
                DatTrangThaiONhap(false);
            }
            catch
            {
                if (version == roomOpenVersion)
                    lb_TrangThaiOnline.Text = "Đang chờ kết nối WebService...";
            }
            finally
            {
                pollingPrivate = false;
            }
        }

        private async void btn_Gui_Click(object? sender, EventArgs e)
        {
            string? roomId = currentPrivateRoomId;
            string content = txt_NoiDung.Text.Trim();
            if (roomId == null || content.Length == 0 || sendingPrivate) return;
            if (content.Length > 2000)
            {
                MessageBox.Show("Tin nhắn tối đa 2000 ký tự.", "Zalu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            sendingPrivate = true;
            btn_Gui.Enabled = false;
            try
            {
                var message = await ApiClientManager.Api.SendMessageAsync(roomId, content);
                if (roomId == currentPrivateRoomId)
                {
                    txt_NoiDung.Clear();
                    privateChat.AddMessage(message);
                }
                await TaiDanhSachTroChuyenAsync(showError: false);   // đưa cuộc trò chuyện lên đầu danh sách
            }
            catch (Exception ex)
            {
                MessageBox.Show(ThongBaoLoi(ex), "Gửi tin nhắn thất bại", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                sendingPrivate = false;
                btn_Gui.Enabled = currentPrivateRoomId != null;
            }
        }

        private async void btn_DinhKem_Click(object? sender, EventArgs e)
        {
            string? roomId = currentPrivateRoomId;
            if (roomId == null || sendingPrivate) return;

            using var dialog = new OpenFileDialog
            {
                Title = "Chọn ảnh/tệp để gửi",
                Filter = "Tệp ảnh (*.jpg;*.jpeg;*.png;*.gif)|*.jpg;*.jpeg;*.png;*.gif|Tất cả tệp (*.*)|*.*",
                Multiselect = false
            };
            if (dialog.ShowDialog() != DialogResult.OK) return;
            if (new FileInfo(dialog.FileName).Length > 20 * 1024 * 1024)
            {
                MessageBox.Show("Kích thước tệp quá lớn. Vui lòng chọn tệp nhỏ hơn 20MB.", "Gửi tệp thất bại",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            sendingPrivate = true;
            btn_DinhKem.Enabled = false;
            try
            {
                string caption = txt_NoiDung.Text.Trim();
                var message = await ApiClientManager.Api.SendFileAsync(roomId, dialog.FileName, caption);
                if (roomId == currentPrivateRoomId)
                {
                    txt_NoiDung.Clear();
                    privateChat.AddMessage(message);
                }
                await TaiDanhSachTroChuyenAsync(showError: false);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ThongBaoLoi(ex), "Gửi tệp thất bại", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                sendingPrivate = false;
                btn_DinhKem.Enabled = currentPrivateRoomId != null;
            }
        }

        // Enter: gửi. Shift+Enter: xuống dòng (ô nhập là Multiline).
        private void txt_NoiDung_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                btn_Gui_Click(sender, EventArgs.Empty);
            }
        }

        // ================================================================ HỖ TRỢ

        private void DatTrangThaiONhap(bool enabled)
        {
            txt_NoiDung.Enabled = enabled;
            btn_Gui.Enabled = enabled;
            btn_DinhKem.Enabled = enabled;
        }

        /// <summary>Xoá các tin của phòng cũ (Dispose để giải phóng control và ảnh) rồi đặt lại TinNhanChat.</summary>
        private void XoaKhungChatRieng()
        {
            flp_TinNhanCaNhan.SuspendLayout();
            while (flp_TinNhanCaNhan.Controls.Count > 0)
                flp_TinNhanCaNhan.Controls[0].Dispose();
            flp_TinNhanCaNhan.ResumeLayout();
            privateChat.Clear();
        }

        private static string ThongBaoLoi(Exception ex)
        {
            if (ex is not ApiException api) return ex.Message;
            return api.Code switch
            {
                "NOT_FRIENDS" => "Hai người cần là bạn bè trước khi nhắn tin riêng.",
                "NOT_MEMBER" => "Bạn không ở trong cuộc trò chuyện này.",
                "ROOM_NOT_FOUND" => "Cuộc trò chuyện không còn tồn tại.",
                "INVALID_MESSAGE" => "Tin nhắn phải từ 1 đến 2000 ký tự.",
                "FILE_TOO_LARGE" => "Tệp quá lớn (tối đa 20MB).",
                "FILE_NOT_ALLOWED" => "Loại tệp này không được gửi.",
                "CANNOT_CONNECT" or "TIMEOUT" => "Không kết nối được WebService.",
                _ when api.StatusCode == 401 => "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
                _ => api.Message
            };
        }

        private static string VietTat(string name)
        {
            string[] parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0].Substring(0, 1).ToUpperInvariant();
            return (parts[0].Substring(0, 1) + parts[^1].Substring(0, 1)).ToUpperInvariant();
        }

        // Màu avatar cố định theo id (cộng mã ký tự, không dùng GetHashCode vì nó đổi mỗi lần chạy).
        private static Color MauAvatar(string id)
        {
            int sum = 0;
            foreach (char c in id) sum += c;
            return MauAvatarList[sum % MauAvatarList.Length];
        }

        private static PictureBox TaoAvatarTron(string text, Color color, int size)
        {
            var avatar = new PictureBox
            {
                Size = new Size(size, size),
                Text = text,
                Font = FontAvatar,
                ForeColor = Color.White,
                BackColor = color,
                SizeMode = PictureBoxSizeMode.StretchImage
            };
            Label lb = new Label
            {
                Text = text,
                Font = FontAvatar,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };
            BoTron(avatar);
            avatar.Controls.Add(lb);
            return avatar;
        }

        /// <summary>Cắt control thành hình tròn (Region).</summary>
        private static void BoTron(Control control)
        {
            using var path = new GraphicsPath();
            path.AddEllipse(0, 0, control.Width, control.Height);
            control.Region = new Region(path);
        }
    }
}
