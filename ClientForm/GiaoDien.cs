using ChatappZalu;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ClientForm
{
    public partial class GiaoDien : Form
    {


        private const string GlobalRoomId = "GLOBAL";
        private bool logoutRequestPending = false;
        private TinNhanChat globalchat = null!;
        private readonly Dictionary<string, string?> globalMemberAvatarPaths = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        private bool globalChatLoaded;
        private bool pollingGlobalMessages;
        private bool sendingGlobalMessage;
        private int globalRoomMemberCount;

        public GiaoDien()
        {
            InitializeComponent();

            this.BackColor = AppColors.Background;
            ChonNutMenu(btn_Chat);
            ChuyenPanelMenu(pnl_Chat);
            pnl_HoiThoaiCaNhan.Visible = false;
            pnl_HoiThoaiNhom.Visible = true;
            globalchat = new TinNhanChat(flp_TinNhanNhom, globalMemberAvatarPaths);
            lb_TenNhom.Text = "Nhóm chat tổng";
            lb_TrangThaiOnlineNhom.Text = "Tất cả tài khoản";
            KhoiTaoNhanTinRieng();   // GiaoDien.NhanTinRieng.cs
            KhoiTaoBanBe();
        }

        private async void GiaoDien_Shown(object? sender, EventArgs e)
        {
            await LoadGlobalChatAsync();
            if (globalChatLoaded) globalChatTimer.Start();
            await TaiDanhSachTroChuyenAsync(showError: false);
            roomListTimer.Start();
        }

        private void GiaoDien_FormClosed(object? sender, FormClosedEventArgs e)
        {
            globalChatTimer.Stop();
            globalChatTimer.Dispose();
            globalchat.Dispose();
            DungNhanTinRieng();
        }

        private bool loadingGlobalChat;

        private async System.Threading.Tasks.Task LoadGlobalChatAsync()
        {
            if (loadingGlobalChat) return;
            loadingGlobalChat = true;
            lb_TenNhom.Text = "Đang tải phòng chat tổng...";
            try
            {
                var room = await ApiClientManager.Api.GetRoomAsync(GlobalRoomId);
                var messages = await ApiClientManager.Api.GetLatestMessagesAsync(GlobalRoomId);

                lb_TenNhom.Text = room.RoomName;
                globalRoomMemberCount = room.Members.Count;
                lb_TrangThaiOnlineNhom.Text = globalRoomMemberCount + " thành viên";
                globalMemberAvatarPaths.Clear();
                foreach (var member in room.Members)
                    globalMemberAvatarPaths[member.Username] = member.AvatarPath;
                globalchat.Clear();

                foreach (var message in messages)
                    globalchat.AddMessage(message);

                globalChatLoaded = true;
                if (messages.Count == 0)
                    globalchat.ShowNotice("Chưa có tin nhắn. Hãy gửi lời chào đầu tiên!");
            }
            catch (ApiException ex)
            {
                lb_TenNhom.Text = "Nhóm chat tổng";
                MessageBox.Show(
                    "Không thể tải phòng chat tổng từ WebService.\n" + ex.Message,
                    "Lỗi tải chat",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                lb_TenNhom.Text = "Nhóm chat tổng";
                MessageBox.Show(
                    "Có lỗi khi tải phòng chat tổng.\n" + ex.Message,
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                loadingGlobalChat = false;
            }
        }

        private async void globalChatTimer_Tick(object? sender, EventArgs e)
        {
            if (pollingGlobalMessages || !globalChatLoaded || !pnl_Chat.Visible)
                return;

            pollingGlobalMessages = true;
            try
            {
                var messages = await ApiClientManager.Api.GetNewMessagesAsync(GlobalRoomId, globalchat.LastMessageId);
                foreach (var message in messages)
                    globalchat.AddMessage(message);
                lb_TrangThaiOnlineNhom.Text = globalRoomMemberCount + " thành viên";
            }
            catch (ApiException ex)
            {
                if (ex.StatusCode == 401)
                {
                    globalChatTimer.Stop();
                    MessageBox.Show(
                        "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
                        "Phiên hết hạn",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                else
                {
                    lb_TrangThaiOnlineNhom.Text = "Đang chờ kết nối WebService...";
                }
            }
            catch
            {
                lb_TrangThaiOnlineNhom.Text = "Đang chờ kết nối WebService...";
            }
            finally
            {
                pollingGlobalMessages = false;
            }
        }


        private bool IsImageFile(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return false;

            string extension = Path.GetExtension(fileName).ToLowerInvariant();

            string[] imageExtensions = { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp" };

            return imageExtensions.Contains(extension);
        }

        private async Task LoadMessageImageAsync(PictureBox picture, Label loadingLabel, string filePath)
        {
            try
            {
                Image image = await ApiClientManager.Api.DownloadImageAsync(filePath);

                if (IsDisposed || picture.IsDisposed)
                {
                    image.Dispose();
                    return;
                }
                picture.Image = image;
                loadingLabel.Visible = false;
            }
            catch (Exception)
            {
                if (!picture.IsDisposed && !loadingLabel.IsDisposed)
                {
                    loadingLabel.Text = "Không thể tải hình ảnh.";
                    loadingLabel.ForeColor = Color.Red;
                }
            }
        }

        private async Task DownloadMessageFileAsync(string filePath, string fileName)
        {
            try
            {
                using SaveFileDialog dialog = new SaveFileDialog();

                dialog.Title = "Lưu tệp đính kèm";
                dialog.FileName = Path.GetFileName(fileName);
                dialog.Filter = "Tất cả tệp|*.*";
                dialog.OverwritePrompt = true;

                if (dialog.ShowDialog() != DialogResult.OK)
                    return;

                byte[] data = await ApiClientManager.Api.DownloadFileAsync(filePath);

                await File.WriteAllBytesAsync(
                    dialog.FileName,
                    data
                );

                MessageBox.Show(
                    "Tải tệp thành công!\n" + dialog.FileName,
                    "Thông báo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể tải tệp.\n" + ex.Message,
                    "Lỗi tải tệp",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private async void btn_DinhKemNhom_Click(object sender, EventArgs e)
        {
            if (sendingGlobalMessage)
                return;
            string content = txt_NoiDungNhom.Text.Trim();
            sendingGlobalMessage = true;
            btn_DinhKemNhom.Enabled = false;
            try
            {
                OpenFileDialog dialog = new OpenFileDialog();
                dialog.Title = "Chọn ảnh/tệp để gửi";
                dialog.Filter = "Tệp ảnh (*.jpg;*.jpeg;*.png;*.gif)|*.jpg;*.jpeg;*.png;*.gif|Tất cả tệp (*.*)|*.*";
                dialog.Multiselect = false;
                var dialogresult = dialog.ShowDialog();
                if (dialogresult == DialogResult.OK)
                {
                    var filePath = dialog.FileName;
                    //Kiem tra kich thuoc file truoc khi gui, neu lon hon 20MB thi hien thong bao loi
                    FileInfo fileInfo = new FileInfo(filePath);
                    if (fileInfo.Length > 20 * 1024 * 1024)
                    {
                        MessageBox.Show(
                            "Kích thước tệp quá lớn. Vui lòng chọn tệp nhỏ hơn 20MB.",
                            "Gửi tệp thất bại",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        return;
                    }
                    var message = await ApiClientManager.Api.SendFileAsync(GlobalRoomId, filePath, content);
                    txt_NoiDungNhom.Clear();
                    globalchat.AddMessage(message);
                    globalChatLoaded = true;
                }
            }
            catch (ApiException ex)
            {
                MessageBox.Show(
                    "Không gửi được tệp.\n" + ex.Message,
                    "Gửi tệp thất bại",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Có lỗi khi gửi tệp.\n" + ex.Message,
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                sendingGlobalMessage = false;
                btn_DinhKemNhom.Enabled = true;
            }
        }

        private async void btn_GuiNhom_Click(object? sender, EventArgs e)
        {
            string content = txt_NoiDungNhom.Text.Trim();
            if (content.Length == 0 || sendingGlobalMessage) return;

            sendingGlobalMessage = true;
            btn_GuiNhom.Enabled = false;
            try
            {
                var message = await ApiClientManager.Api.SendMessageAsync(GlobalRoomId, content);
                txt_NoiDungNhom.Clear();
                globalchat.AddMessage(message);
                globalChatLoaded = true;
            }
            catch (ApiException ex)
            {
                MessageBox.Show(
                    "Không gửi được tin nhắn.\n" + ex.Message,
                    "Gửi tin nhắn thất bại",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Có lỗi khi gửi tin nhắn.\n" + ex.Message,
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                sendingGlobalMessage = false;
                btn_GuiNhom.Enabled = true;
            }
        }

        private void txt_NoiDungNhom_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && e.Shift)
            {
                e.SuppressKeyPress = true;
                btn_GuiNhom_Click(sender, EventArgs.Empty);
            }
        }

        private async void btn_Chat_Click(object sender, EventArgs e)
        {
            ChonNutMenu(btn_Chat);
            ChuyenPanelMenu(pnl_Chat);
            roomListTimer.Start();
            await TaiDanhSachTroChuyenAsync(showError: false);
            if (currentPrivateRoomId != null)
            {
                privateChatTimer.Start();   // đang mở chat riêng: chỉ polling phòng đó
                return;
            }
            if (!globalChatLoaded)
                await LoadGlobalChatAsync();
            if (globalChatLoaded) globalChatTimer.Start();
        }

        private async void btn_Friend_Click(object sender, EventArgs e)
        {
            globalChatTimer.Stop();
            privateChatTimer.Stop();
            roomListTimer.Stop();
            ChonNutMenu(btn_Friend);
            ChuyenPanelMenu(pnl_Friend);
            ChuyenPanelBanBe(pnl_DanhSachBan);
            ChonNutBanBe(btn_DanhSachBan);
            showingSearchResults = false;
            txt_TimKiemBan.Clear();
            await TaiDanhSachBanBeAsync();
            await TaiLoiMoiKetBanAsync();   // cập nhật số lời mời trên nút "Lời Mời"
        }

        private async void btn_Setting_Click(object sender, EventArgs e)
        {
            globalChatTimer.Stop();
            privateChatTimer.Stop();
            roomListTimer.Stop();
            ChonNutMenu(btn_Setting);
            ChuyenPanelMenu(pnl_Setting);
            ChuyenPanelCaiDat(pnl_TaiKhoan);
            ChonNutCaiDat(btn_TaiKhoan);
            await LoadAccountProfileAsync();
        }


        /*private void HienThiPhongChatTong()
        {
            Panel item = new Panel();

            item.Width = flp_DanhSachChat.ClientSize.Width - 5;
            item.Height = 65;
            item.BackColor = Color.White;
            item.Margin = new Padding(0, 0, 0, 5);
            item.Cursor = Cursors.Hand;

            Label lbTenPhong = new Label();
            lbTenPhong.Text = "Nhóm chat tổng";
            lbTenPhong.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            lbTenPhong.Location = new Point(15, 10);
            lbTenPhong.AutoSize = true;

            Label lbMoTa = new Label();
            lbMoTa.Text = "Tất cả mọi người";
            lbMoTa.Font = new Font("Segoe UI", 8);
            lbMoTa.ForeColor = Color.Gray;
            lbMoTa.Location = new Point(15, 35);
            lbMoTa.AutoSize = true;

            item.Controls.Add(lbTenPhong);
            item.Controls.Add(lbMoTa);

            flp_DanhSachChat.Controls.Add(item);
        }*/

        private void pnl_Chatting_Paint(object sender, PaintEventArgs e)
        {

        }

        private void pnl_List_Paint(object sender, PaintEventArgs e)
        {

        }



        private async void btn_LogOut_Click(object sender, EventArgs e)
        {
            if (logoutRequestPending)
                return;

            logoutRequestPending = true;
            btn_LogOut.Enabled = false;

            try
            {
                await ApiClientManager.Api.LogoutAsync();

                MessageBox.Show(
                    "Đăng xuất thành công!",
                    "Zalu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                this.Hide();
                Login login = new Login();
                login.ShowDialog();
                this.Close();
            }
            catch (ApiException ex)
            {
                MessageBox.Show(
                    "Không thể đăng xuất qua WebService.\n" + ex.Message,
                    "Lỗi kết nối",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Đăng xuất thất bại.\n" + ex.Message,
                    "Lỗi kết nối",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                logoutRequestPending = false;
                btn_LogOut.Enabled = true;
            }
        }


        private async void btn_TaiKhoan_Click(object sender, EventArgs e)
        {
            ChuyenPanelCaiDat(pnl_TaiKhoan);
            ChonNutCaiDat(btn_TaiKhoan);
            await LoadAccountProfileAsync();
        }

        private async System.Threading.Tasks.Task LoadAccountProfileAsync() //load dữ liệu của tài khoản lên giao diện
        {
            btn_TaiKhoan.Enabled = false;
            try
            {
                var profile = await ApiClientManager.Api.GetMeAsync();
                var user = profile.User;

                ln_DisplayUsername.Text = user.DisplayName;
                lb_Username.Text = "@" + user.Username;
                ln_UserEmail.Text = profile.Email;
                txt_Info.Text = string.IsNullOrWhiteSpace(user.Bio)
                    ? "Chưa có thông tin giới thiệu."
                    : user.Bio;


                // Căn giữa lại 2 label sau khi đã load xong dữ liệu, vì AutoSize = true sẽ làm lệch khi độ dài tên thay đổi
                ln_DisplayUsername.Left = (pnl_TaiKhoan.Width - ln_DisplayUsername.Width) / 2;
                lb_Username.Left = (pnl_TaiKhoan.Width - lb_Username.Width) / 2;
                ln_UserEmail.Left = (pnl_TaiKhoan.Width - ln_UserEmail.Width) / 2;
                Avatar.Left = (pnl_TaiKhoan.Width - Avatar.Width) / 2;

                txt_EditDisplayUser.Text = user.DisplayName;
                txt_EditUser.Text = user.Username;
                txt_EditUser.ReadOnly = true;
                txt_EditInfo.Text = user.Bio ?? "";
                string displayName;
                string[] parts = user.DisplayName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 1)
                    displayName = (parts[0][0].ToString() + parts[^1][0]).ToUpperInvariant();
                else
                    displayName = user.DisplayName.Length == 0 ? "?" : user.DisplayName.Substring(0, 1).ToUpperInvariant();
                var initials = new Label
                {
                    Dock = DockStyle.Fill,
                    Text = displayName,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(30, 41, 59),
                    BackColor = Color.Transparent
                };
                initials.Click += Avatar_Click;
                var region = new GraphicsPath();
                region.AddEllipse(0, 0, Avatar.Size.Width, Avatar.Size.Height);
                Avatar.Region = new Region(region);
                Avatar.Controls.Add(initials);
                if (!string.IsNullOrWhiteSpace(user.AvatarPath))
                {
                    try
                    {
                        Image? avatarimage = await ApiClientManager.Api.DownloadImageAsync(user.AvatarPath);
                        if (avatarimage != null)
                        {
                            Avatar.Controls.Clear();
                            Avatar.Image = avatarimage;
                            Avatar.SizeMode = PictureBoxSizeMode.StretchImage;
                            Avatar.BackgroundImageLayout = ImageLayout.Zoom;
                        }
                    }
                    catch
                    {
                        // Nếu không tải được ảnh đại diện, vẫn hiển thị chữ cái đầu
                    }
                }
            }
            catch (ApiException ex)
            {
                MessageBox.Show(
                    "Không thể tải thông tin tài khoản từ WebService.\n" + ex.Message,
                    "Lỗi tải tài khoản",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Có lỗi khi tải thông tin tài khoản.\n" + ex.Message,
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                btn_TaiKhoan.Enabled = true;
            }
        }

        private async void btn_Nhom_Click(object sender, EventArgs e)
        {
            await MoChatTongAsync();   // GiaoDien.NhanTinRieng.cs: đóng chat riêng, mở lại Nhóm chat tổng
        }

        //Chức năng đổi email trong giao diện người dùng, chuaw có logic xử lý, chỉ có phần khai báo sự kiện
        private async void btn_DoiEmail_Click(object sender, EventArgs e)
        {
            string newEmail = txt_EmailMoi.Text.Trim();
            string password = txt_XacNhanMatKhauDoiEmail.Text;
            if (string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Vui lòng nhập mật khẩu để xác nhận đổi email.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(newEmail))
            {
                MessageBox.Show("Vui lòng nhập email mới.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            btn_DoiEmail.Enabled = false;
            try
            {
                await ApiClientManager.Api.ChangeEmailAsync(newEmail, password);
                MessageBox.Show("Đổi email thành công!", "Zalu", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txt_EmailMoi.Clear();
                txt_XacNhanMatKhauDoiEmail.Clear();
                await LoadAccountProfileAsync();

            }
            catch (ApiException ex)
            {
                string errorMessage = ex.Code switch
                {
                    "WRONG_PASSWORD" => "Mật khẩu không đúng.",
                    "INVALID_EMAIL" => "Email không hợp lệ.",
                    "Email_EXISTS" => "Email đã được sử dụng.",
                    "CANNOT_CONNECT" => "Không thể kết nối tới WebService.",
                    _ => ex.StatusCode == 401 ? "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại." : "Không thể đổi email qua WebService."
                };
                MessageBox.Show(errorMessage, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Đổi email thất bại.\n" + ex.Message, "Lỗi kết nối", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btn_DoiEmail.Enabled = true;
            }
        }
        // Chức năng đổi mật khẩu trong giao diện người dùng, kiểm tra các trường nhập liệu và gọi API để thay đổi mật khẩu.
        private async void btn_DoiMatKhau_Click(object sender, EventArgs e)
        {
            string oldPassword = txt_MatKhauCu.Text;
            if (string.IsNullOrWhiteSpace(oldPassword))
            {
                MessageBox.Show("Vui lòng nhập mật khẩu cũ.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string newPassword = txt_MatKhauMoi.Text;
            if (string.IsNullOrWhiteSpace(newPassword))
            {
                MessageBox.Show("Vui lòng nhập mật khẩu mới.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string confirmPassword = txt_XacNhanMatKhau.Text;
            if (string.IsNullOrWhiteSpace(confirmPassword))
            {
                MessageBox.Show("Vui lòng xác nhận mật khẩu mới.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (newPassword != confirmPassword)
            {
                MessageBox.Show("Mật khẩu mới và xác nhận mật khẩu không khớp.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            btn_DoiMatKhau.Enabled = false;
            try
            {
                await ApiClientManager.Api.ChangePasswordAsync(oldPassword, newPassword);
                MessageBox.Show("Đổi mật khẩu thành công!", "Zalu", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txt_MatKhauCu.Clear();
                txt_MatKhauMoi.Clear();
                txt_XacNhanMatKhau.Clear();

            }
            catch (ApiException ex)
            {
                string errorMessage = ex.StatusCode switch
                {
                    400 => "Mật khẩu cũ không đúng.",
                    401 => "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
                    _ => "Không thể đổi mật khẩu qua WebService."
                };
                MessageBox.Show(errorMessage, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Đổi mật khẩu thất bại.\n" + ex.Message, "Lỗi kết nối", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btn_DoiMatKhau.Enabled = true;
            }
        }

        // Các phương thức xử lý sự kiện click trên các nút menu, chuyển đổi panel và chọn nút tương ứng.
        private void btn_BaoMat_Click(object sender, EventArgs e)
        {
            ChuyenPanelCaiDat(pnl_BaoMat);
            ChonNutCaiDat(btn_BaoMat);
        }
        private async void btn_DanhSachBan_Click(object sender, EventArgs e)
        {
            ChuyenPanelBanBe(pnl_DanhSachBan);
            ChonNutBanBe(btn_DanhSachBan);
            showingSearchResults = false;
            txt_TimKiemBan.Clear();
            await TaiDanhSachBanBeAsync();
        }

        private async void btn_LoiMoiKetBan_Click(object sender, EventArgs e)
        {
            ChuyenPanelBanBe(pnl_LoiMoiKetBan);
            ChonNutBanBe(btn_LoiMoiKetBan);
            await TaiLoiMoiKetBanAsync();
        }
        // Các phương thức xử lý giao diện người dùng: chọn nút menu, chuyển panel, xử lý sự kiện click, hover, v.v.

        // Chuyen đổi màu nền và màu chữ của nút được chọn trong menu chính.
        private void ChonNutMenu(Button nutDuocChon)
        {
            Button[] danhSachNut =
            {
                btn_Chat, btn_Friend, btn_Setting
            };
            foreach (Button nut in danhSachNut)
            {
                nut.BackColor = AppColors.Surface;
                nut.ForeColor = AppColors.TextSecondary;
            }
            nutDuocChon.BackColor = AppColors.Selected;
            nutDuocChon.ForeColor = AppColors.Primary;
        }

        // Chuyen đổi màu nền và màu chữ của nút được chọn trong menu bạn bè.
        private void ChonNutBanBe(Button nutDuocChon)
        {
            Button[] danhSachNut =
            {
                btn_LoiMoiKetBan, btn_DanhSachBan
            };
            foreach (Button nut in danhSachNut)
            {
                nut.BackColor = AppColors.Surface;
                nut.ForeColor = AppColors.TextSecondary;
            }
            nutDuocChon.BackColor = AppColors.Selected;
            nutDuocChon.ForeColor = AppColors.Primary;
        }

        // Chuyen đổi màu nền và màu chữ của nút được chọn trong menu cài đặt.
        private void ChonNutCaiDat(Button nutDuocChon)
        {
            Button[] danhSachNut =
            {
                btn_BaoMat, btn_TaiKhoan
            };
            foreach (Button nut in danhSachNut)
            {
                nut.BackColor = AppColors.Surface;
                nut.ForeColor = AppColors.TextSecondary;
            }
            nutDuocChon.BackColor = AppColors.Selected;
            nutDuocChon.ForeColor = AppColors.Primary;
        }

        // Chuyển đổi hiển thị các panel trong menu chính, chỉ hiển thị panel được chọn.
        private void ChuyenPanelMenu(Panel PanelDuocChon)
        {
            Panel[] danhSachpanel =
            {
                pnl_Chat, pnl_Friend, pnl_Setting
            };
            foreach (Panel pnl in danhSachpanel)
            {
                pnl.Visible = false;
            }
            PanelDuocChon.Visible = true;
        }

        // Chuyển đổi hiển thị các panel trong menu bạn bè, chỉ hiển thị panel được chọn.
        private void ChuyenPanelBanBe(Panel PanelDuocChon)
        {
            Panel[] danhSachpanel =
            {
                pnl_LoiMoiKetBan, pnl_DanhSachBan
            };
            foreach (Panel pnl in danhSachpanel)
            {
                pnl.Visible = false;
            }
            PanelDuocChon.Visible = true;
        }

        // Chuyển đổi hiển thị các panel trong menu cài đặt, chỉ hiển thị panel được chọn.
        private void ChuyenPanelCaiDat(Panel PanelDuocChon)
        {
            Panel[] danhSachpanel =
            {
                pnl_TaiKhoan, pnl_BaoMat
            };
            foreach (Panel pnl in danhSachpanel)
            {
                pnl.Visible = false;
            }
            PanelDuocChon.Visible = true;
        }

        // Các phương thức xử lý sự kiện hover chuột trên nút đăng xuất, thay đổi màu nền và màu chữ khi chuột vào hoặc rời khỏi nút.
        private void btn_LogOut_MouseEnter(object sender, EventArgs e)
        {
            btn_LogOut.ForeColor = AppColors.Danger;
        }

        private void btn_LogOut_MouseLeave(object sender, EventArgs e)
        {
            btn_LogOut.BackColor = AppColors.Surface;
            btn_LogOut.ForeColor = AppColors.TextSecondary;
        }

        // Các phương thức xử lý sự kiện hover chuột trên nút gửi tin nhắn, thay đổi màu nền khi chuột vào hoặc rời khỏi nút.
        private void btn_Gui_MouseEnter(object sender, EventArgs e)
        {
            btn_Gui.BackColor = AppColors.PrimaryHover;
        }

        private void btn_Gui_MouseLeave(object sender, EventArgs e)
        {
            btn_Gui.BackColor = AppColors.Primary;
        }

        // Các phương thức xử lý sự kiện hover chuột trên nút đổi mật khẩu, thay đổi màu nền khi chuột vào hoặc rời khỏi nút.
        private void btn_DoiMatKhau_MouseEnter(object sender, EventArgs e)
        {
            btn_DoiMatKhau.BackColor = AppColors.PrimaryHover;
        }

        private void btn_DoiMatKhau_MouseLeave(object sender, EventArgs e)
        {
            btn_DoiMatKhau.BackColor = AppColors.Primary;
        }

        // Các phương thức xử lý sự kiện hover chuột trên nút đổi email, thay đổi màu nền khi chuột vào hoặc rời khỏi nút.
        private void btn_DoiEmail_MouseEnter(object sender, EventArgs e)
        {
            btn_DoiEmail.BackColor = AppColors.PrimaryHover;
        }

        private void btn_DoiEmail_MouseLeave(object sender, EventArgs e)
        {
            btn_DoiEmail.BackColor = AppColors.Primary;
        }

        private async void btn_LuuInfo_Click(object sender, EventArgs e)
        {
            string newDisplayName = txt_EditDisplayUser.Text.Trim();
            string newBio = txt_EditInfo.Text.Trim();
            if (string.IsNullOrWhiteSpace(newDisplayName))
            {
                MessageBox.Show("Tên hiển thị không được để trống.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                await ApiClientManager.Api.UpdateProfileAsync(newDisplayName, newBio);
                MessageBox.Show("Cập nhật thông tin thành công!", "Zalu", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await LoadAccountProfileAsync();

            }
            catch (AggregateException ex) when (ex.InnerException is ApiException apiEx)
            {
                string errorMessage = apiEx.Code switch
                {
                    "INVALID_BIO" => "Thông tin giới thiệu tối đa 200 ký tự.",
                    _ => "Không thể cập nhật thông tin qua WebService."
                };
                MessageBox.Show(errorMessage, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Cập nhật thông tin thất bại.\n" + ex.Message, "Lỗi kết nối", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Avatar_Click(object? sender, EventArgs e)
        {
            try
            {
                OpenFileDialog dialog = new OpenFileDialog();
                dialog.Title = "Chọn ảnh đại diện";
                dialog.Filter = "Tệp ảnh (*.jpg;*.jpeg;*.png;*.gif)|*.jpg;*.jpeg;*.png;*.gif|Tất cả tệp (*.*)|*.*";
                dialog.Multiselect = false;
                var dialogresult = dialog.ShowDialog();
                if (dialogresult == DialogResult.OK)
                {
                    var filePath = dialog.FileName;
                    FileInfo fileInfo = new FileInfo(filePath);
                    if (fileInfo.Length > 5 * 1024 * 1024)
                    {
                        MessageBox.Show(
                            "Kích thước ảnh quá lớn. Vui lòng chọn ảnh nhỏ hơn 5MB.",
                            "Đổi ảnh đại diện thất bại",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        return;
                    }
                    _ = ApiClientManager.Api.UploadAvatarAsync(filePath).ContinueWith(async task =>
                    {
                        if (task.IsFaulted)
                        {
                            MessageBox.Show(
                                "Không thể tải ảnh đại diện lên WebService.\n" + task.Exception?.GetBaseException().Message,
                                "Lỗi tải ảnh",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                        }
                        else
                        {
                            await LoadAccountProfileAsync();
                        }
                    }, TaskScheduler.FromCurrentSynchronizationContext());
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Có lỗi khi đổi ảnh đại diện.\n" + ex.Message,
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private async void btn_TaoNhom_Click(object sender, EventArgs e)
        {
            await MoFormTaoNhomAsync();
        }
    }
}
