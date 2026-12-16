using ChatappZalu;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Drawing.Drawing2D;
using System.Text;
//using static System.Windows.Forms.VisualStyles.VisualStyleElement;


namespace ClientForm
{
    /// <summary>
    /// Lưu vị trí của 1 dòng tin nhắn để căn lại khi form đổi kích thước.
    /// </summary>
    internal sealed class MessageRowLayout
    {
        public bool IsMine { get; }
        public Panel Bubble { get; }
        public PictureBox Avatar { get; }
        public Button Delete { get; }
        public MessageRowLayout(bool ismine, Panel bubble, PictureBox avatar, Button delete)
        {
            IsMine = ismine;
            Bubble = bubble;
            Avatar = avatar;
            Delete = delete;
        }
    }


    /// Tự dựng khung chat (bong bóng + avatar + ảnh/tệp) vào 1 FlowLayoutPanel bất kỳ.
    /// Mỗi khung chat (chat tổng, chat cá nhân, chat nhóm...) tạo 1 đối tượng riêng,
    /// nên trạng thái (tin đã vẽ, id tin cuối) không bị lẫn vào nhau.
    internal sealed class TinNhanChat : IDisposable
    {
        private static readonly Font SystemNoticeFont = new("Segoe UI", 9.5F);
        private static readonly Color[] MauAvatarList =
        {
            Color.FromArgb(37, 99, 235), Color.FromArgb(13, 148, 136), Color.FromArgb(234, 88, 12),
            Color.FromArgb(147, 51, 234), Color.FromArgb(219, 39, 119), Color.FromArgb(71, 85, 105)
        };
        private const int AvatarSize = 42;
        private const int DeleteSize = 30;
        private const int Gap = 8;

        //Khung sẽ chứa tin nhắn. Đây là chỗ khiến class dùng lại được: mỗi đối tượng được truyền một flow khác nhau.
        private readonly FlowLayoutPanel flow;
        //Danh sách id các tin đã vẽ. HashSet không chứa phần tử trùng, dùng để tránh vẽ một tin hai lần.
        private readonly HashSet<long> renderedMessageIds = new();
        //avatarPaths: tra từ username ra đường dẫn avatar.
        //avatarCache: lưu ảnh avatar đã tải, để người gửi 10 tin thì chỉ tải ảnh 1 lần.
        //StringComparer.OrdinalIgnoreCase: so sánh key không phân biệt hoa thường.
        private readonly Dictionary<string, string?> avatarPaths;
        private readonly Dictionary<string, Image> avatarCache = new(StringComparer.OrdinalIgnoreCase);
        //Id tin mới nhất đã vẽ. Bên ngoài chỉ đọc được, chỉ class này mới sửa được (private set). Dùng cho GetNewMessagesAsync(roomId, afterId) khi polling.
        public long LastMessageId { get; private set; }

        public bool HasMessages => renderedMessageIds.Count > 0;

        public TinNhanChat(FlowLayoutPanel flow, Dictionary<string, string?>? avatarPaths = null)
        {
            this.flow = flow;
            this.avatarPaths = avatarPaths ?? new Dictionary<string, string?> (StringComparer.OrdinalIgnoreCase);
            flow.SizeChanged += (s, e) => Relayout(); //Tự căn lại tin nhắn khi khung đổi kích thước
        }

        public void Clear()
        {
            flow.Controls.Clear();
            renderedMessageIds.Clear();
            LastMessageId = 0;
        }

        public void ShowNotice(string text)
        {
            flow.Controls.Clear();
            flow.Controls.Add(new Label
            {
                AutoSize = true,
                Text = text,
                Font=new Font("Segoe UI", 10F),
                ForeColor=AppColors.TextSecondary,
                Margin=new Padding(12)
            });
        }

        public void AddMessage(MessageDto message)
        {
            //Chặn trùng và cập nhật id
            if (!renderedMessageIds.Add(message.MessageId))
                return;

            //Cập nhật id lớn nhất để lần polling sau chỉ lấy tin mới hơn.
            if (message.MessageId > LastMessageId)
                LastMessageId = message.MessageId;

            const string systemPrefix = "SYSTEM_NOTICE|";
            const string previousSystemPrefix = "\u001FSYS:";
            if (!message.IsDeleted && message.Content != null &&
                (message.Content.StartsWith(systemPrefix, StringComparison.Ordinal) || message.Content.StartsWith(previousSystemPrefix, StringComparison.Ordinal)))
            {
                string prefix = message.Content.StartsWith(systemPrefix, StringComparison.Ordinal) ? systemPrefix : previousSystemPrefix;
                string text = message.Content[prefix.Length..];
                int width = Math.Max(200, GetRowWidth() - 24);
                var measured = TextRenderer.MeasureText(text, SystemNoticeFont, new Size(width - 20, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                var notice = new Panel
                {
                    Width = width, Height = measured.Height + 16, Margin = new Padding(8, 5, 8, 5),
                    BackColor = Color.Transparent
                };
                notice.Controls.Add(new Label
                {
                    Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                    Font = SystemNoticeFont, ForeColor = AppColors.TextSecondary, BackColor = Color.Transparent,
                    Padding = new Padding(8, 4, 8, 4)
                });
                flow.Controls.Add(notice);
                return;
            }

            //Nếu khung đang chỉ có đúng một Label, tức dòng thông báo, thì xóa nó trước khi thêm tin thật.
            //Mỗi tin là một Panel nên chỉ có thông báo mới là Label.
            if (flow.Controls.Count == 1 && flow.Controls[0] is Label)
                flow.Controls.Clear();

            //Tính kích thước và phân loại
            int rowWidth = GetRowWidth(); //Chiều rộng một dòng.
            int maxBubbleWidth = Math.Max(160, Math.Min(440, rowWidth - AvatarSize - DeleteSize - 2*Gap - 20)); //Kích thước bong bóng chat tối đa
            //Kiểm tra tin nhắn người gửi là mình hay không 
            bool isMine = string.Equals(message.Sender, ApiClientManager.Api.Username, StringComparison.OrdinalIgnoreCase);

            //hasFile: có tệp (gồm cả ảnh). isImage: là tệp và đuôi là ảnh. Cả hai sai thì là tin chữ
            bool hasFile = !message.IsDeleted && !string.IsNullOrWhiteSpace(message.FilePath);
            bool isImage = hasFile && IsImageFile(message.FileName);
            string headerText = message.SenderName + " . " + message.SentAt.ToString("HH:mm") /* giờ từ SQL Server đã là giờ máy chủ, không ToLocalTime() nữa (bị lệch +7) */;
            string fileName = Path.GetFileName(message.FileName ?? "Tệp đính kèm");
            string bodyText = message.IsDeleted ? "Tin nhắn đã bị xóa" : message.Content ?? "";
            
            //Font chỉ dung để đo chữ tự giải phóng khi hàm kết thúc 
            using var headerFont=new Font("Segoe UI", 9F, FontStyle.Bold);
            using var bodyFont = new Font("Segoe UI", 10F);
            const TextFormatFlags wrapFlags = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl;

            //Đo kích thước chữ 
            string measureText = hasFile ? fileName : bodyText;
            Size measureBody = TextRenderer.MeasureText(measureText, bodyFont, new Size(maxBubbleWidth - 24, int.MaxValue), wrapFlags);
            Size measureHeader = TextRenderer.MeasureText(headerText, headerFont);

            //Lấy kích thước chiều rộng vừa đủ cho chữ trong bong bóng 
            int bubbleWidth = Math.Min(maxBubbleWidth, Math.Max(180, Math.Max(measureBody.Width, measureHeader.Width) + 20));  
            int bodyWidth = bubbleWidth - 20; //Chiều rộng vùng chứa nội dung trong bong bóng(bubbleWidth)

            //Tính chiều cao nội dung 
            int contentHeight;
            if (isImage)
                contentHeight = 180;
            else if (hasFile)
                contentHeight = 46;
            else
                contentHeight = Math.Max(20, TextRenderer.MeasureText(bodyText, bodyFont, new Size(bodyWidth, int.MaxValue), wrapFlags).Height + 2);

            int bubbleHeight = 30 + contentHeight; //Chiều cao tạm: 30px cho header + nội dung

            //Tính chiều cao chú thích (chữ đi kèm ảnh/tệp) rồi cộng vào bong bóng
            int captionHeight = 0;
            if(hasFile && !string.IsNullOrWhiteSpace(bodyText))
            {
                captionHeight = TextRenderer.MeasureText(bodyText, bodyFont, new Size(bodyWidth, int.MaxValue), wrapFlags).Height + 6;
                bubbleHeight += captionHeight;
            }
            bubbleHeight += 18;//Cộng 18px đệm phia dưới 

            //Thiết kế bong bóng chat sau khi đã tính toán kích thước 

            var row = new Panel //Tạo 1 panel trong suốt chứa bong bóng chat, avatar
            {
                Width = rowWidth,
                Height = bubbleHeight + 8,
                Margin = new Padding(4),
                BackColor = Color.Transparent
            };
            var bubble = new Panel //Tạo bong bóng chat
            {
                Size = new Size(bubbleWidth, bubbleHeight),
                Location = new Point(BubbleX(isMine, rowWidth, bubbleWidth, AvatarSize), 4),//BubbleX xác định vị trí bong bóng nếu là của mình và ngược lại
                BackColor = isMine ? AppColors.SentMessage : AppColors.Surface,
                BorderStyle = BorderStyle.FixedSingle
            };
            bubble.Controls.Add(new Label //Thêm header chứa thông tin người gửi và giờ vào trong bong bóng
            {
                Name="header",
                AutoSize = false,
                Text = headerText,
                TextAlign = isMine ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = AppColors.TextSecondary,
                Location = new Point(10, 7),
                Size = new Size(bodyWidth, 18)
            });

            //Xác định vị trí thêm nội dung tin nhắn trong bong bóng
            int contentY = 30;

            if (isImage)
            {
                contentY = AddImageContent(bubble, message.FilePath!, bodyWidth, contentY);// //Thêm khung ảnh vào bong bóng, trả về Y mới để đặt chú thích bên dưới
            }
            else if (hasFile)
            {
                contentY = AddFileContent(bubble, message.FilePath!, fileName, bodyFont, bodyWidth, contentY);// Tương tự như trên
            }
            else//Tin nhắn chữ thường chứa nội dung 
            {
                bubble.Controls.Add(new Label
                {
                    Name="content",
                    AutoSize = false,
                    Text = bodyText,
                    Font = new Font("Segoe UI", 10F),
                    ForeColor = AppColors.TextPrimary,
                    Location = new Point(10, contentY),
                    Size = new Size(bodyWidth, contentHeight)
                });
            }

            ////Thêm chú thích bên dưới ảnh/tệp (nếu người gửi có nhập chữ)
            if (hasFile && !string.IsNullOrWhiteSpace(bodyText))
            {
                bubble.Controls.Add(new Label
                {
                    Name = "content",
                    AutoSize = false,
                    Text = bodyText,
                    Font = new Font("Segoe UI", 10F),
                    ForeColor = AppColors.TextPrimary,
                    Location = new Point(10, contentY),
                    Size = new Size(bodyWidth, captionHeight)
                });
            }
            //Thêm ô avatar bên cạnh bong bóng chat 
            var avatar = new PictureBox
            {
                Size = new Size(AvatarSize, AvatarSize),
                Location = new Point(isMine ? rowWidth - AvatarSize - 8 : 8, (row.Height - AvatarSize) / 2),
                BackColor = MauAvatar(message.SenderName),
                SizeMode = PictureBoxSizeMode.StretchImage
            };
            var region = new GraphicsPath();
            region.AddEllipse(0, 0, AvatarSize, AvatarSize);
            avatar.Region = new Region(region);
            //Hình hiển thị tạm là chữ cái nếu user không có ảnh
            var initials = new Label
            {
                Dock = DockStyle.Fill,
                Text = GetInitials(message.SenderName),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent
            };
            avatar.Controls.Add(initials);
            var delete = new Button
            {
                Size = new Size(DeleteSize, DeleteSize),
                Location = new Point(DeleteX(isMine, bubble.Left, bubbleWidth, DeleteSize), bubble.Bottom - DeleteSize),
                Text = "🗑️",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = AppColors.TextSecondary,
                BackColor = AppColors.Surface,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                TabStop = false,
                UseMnemonic = false,
                Visible = !message.IsDeleted && isMine
            };
            delete.FlatAppearance.BorderSize = 0;
            delete.FlatAppearance.MouseOverBackColor = AppColors.Border;
            delete.FlatAppearance.MouseDownBackColor = AppColors.Selected;
            var deleteRegion = new GraphicsPath();
            deleteRegion.AddEllipse(0, 0, DeleteSize, DeleteSize);
            delete.Region = new Region(deleteRegion);
            //Gộp bong bóng chat và avatar vào lại với nhau 
            row.Controls.Add(bubble);
            row.Controls.Add(avatar);
            row.Controls.Add(delete);
            row.Tag = new MessageRowLayout(isMine, bubble, avatar, delete); //Cất thông tin vào Tag để Relayout() lấy lại khi căn vị trí.

            ////Thêm dòng tin nhắn vào khung chat (flow)
            flow.Controls.Add(row);
            flow.ScrollControlIntoView(row);//Tự động cuộn xuống khi tin nhắn mới xuất hiện

            //Nếu user có ảnh thì tải lên thay vì chữ cái 
            if (avatarPaths.TryGetValue(message.Sender, out string? avatarPath) && !string.IsNullOrWhiteSpace(avatarPath))
                _ = LoadAvatarAsync(avatar, initials, avatarPath); //Chạy ngầm, không chờ kết quả để giao diện không bị đứng.

            avatar.Click += (s, e) =>
            {
                using var profileForm = new Profile(message.Sender, avatar.Image);
                profileForm.ShowDialog();
            };
            initials.Click += (s, e) =>
            {
                using var profileForm = new Profile(message.Sender, avatar.Image);
                profileForm.ShowDialog();
            };
            delete.Click += async (s, e) =>
            {
                delete.Enabled = false;
                try
                {
                    await ApiClientManager.Api.DeleteMessageAsync(message.MessageId);
                    XoaTinNhan(row, bubble, delete);
                }
                catch (ApiException ex)
                {
                    string apimessage = ex.Code switch
                    {
                        "NOT_OWNER" => "Chỉ xoá được tin nhắn của mình.",
                        "MESSAGE_NOT_FOUND" => "Không tìm thấy tin nhắn.",
                        _ => ex.StatusCode == 401 ? "Không thể xáo tin do mất kết nối, vui lòng kết nối lại." : "Không thể xóa tin nhắn qua Webservice."
                    };
                    MessageBox.Show(apimessage, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Xóa tin nhắn thất bại.\n" + ex.Message, "Lỗi kết nối", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    delete.Enabled = true;
                }
            };
        }

        private void XoaTinNhan(Panel row, Panel bubble, Button delete)
        {
            delete.Visible = false;

            Label? header = null;
            for (int i = bubble.Controls.Count - 1; i >= 0; i--)
            {
                Control ctrl = bubble.Controls[i];
                if (ctrl.Name == "header" && ctrl is Label h)
                {
                    header = h;
                    continue;
                }
                bubble.Controls.RemoveAt(i);
                ctrl.Dispose();
            }

            const string deletedText = "Tin nhắn đã bị xóa";
            int rowWidth = GetRowWidth();
            int maxBubbleWidth = Math.Max(160, Math.Min(440, rowWidth - AvatarSize - DeleteSize - 2 * Gap - 20));
            const TextFormatFlags wrapFlags = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl;

            using var bodyFont = new Font("Segoe UI", 10F, FontStyle.Italic);
            Size measureBody = TextRenderer.MeasureText(deletedText, bodyFont, new Size(maxBubbleWidth - 24, int.MaxValue), wrapFlags);
            int headerWidth = header != null ? TextRenderer.MeasureText(header.Text, header.Font).Width : 0;

            int bubbleWidth = Math.Min(maxBubbleWidth, Math.Max(180, Math.Max(measureBody.Width, headerWidth) + 20));
            int bodyWidth = bubbleWidth - 20;
            int contentHeight = Math.Max(20, TextRenderer.MeasureText(deletedText, bodyFont, new Size(bodyWidth, int.MaxValue), wrapFlags).Height + 2);

            if (header != null)
                header.Width = bodyWidth;

            bubble.Controls.Add(new Label
            {
                AutoSize = false,
                Text = deletedText,
                Font = new Font("Segoe UI", 10F),
                ForeColor = AppColors.TextPrimary,
                Location = new Point(10, 30),
                Size = new Size(bodyWidth, contentHeight)
            });

            bubble.Size = new Size(bubbleWidth, 30 + contentHeight + 18);
            row.Height = bubble.Height + 8;
            Relayout();
        }

        ////Căn lại các dòng tin khi khung chat đổi kích thước
        public void Relayout()
        {
            int rowWidth = GetRowWidth();
            foreach (Control control in flow.Controls)
            {
                if (control is not Panel row || row.Tag is not MessageRowLayout layout)
                    continue;

                row.Width = rowWidth;
                layout.Bubble.Location = new Point(
                    BubbleX(layout.IsMine, rowWidth, layout.Bubble.Width, layout.Avatar.Width), 4);

                layout.Avatar.Location = new Point(
                    layout.IsMine ? rowWidth - layout.Avatar.Width - 8 : 8,
                    (row.Height - layout.Avatar.Height) / 2);

                layout.Delete.Location = new Point(
                    DeleteX(layout.IsMine, layout.Bubble.Left, layout.Bubble.Width, layout.Delete.Width),
                    layout.Bubble.Bottom - layout.Delete.Height);
            }
        }

        //Giải phóng từng ảnh trong avatarCache rồi xóa cache. Ảnh Image giữ bộ nhớ không tự giải phóng, nên phải làm tay.
        public void Dispose()
        {
            foreach (var image in avatarCache.Values)
                image.Dispose();
            avatarCache.Clear();
        }

        //Tạo 1 khung hiển thị nếu tin nhắn là ảnh 
        private int AddImageContent(Panel bubble, string filePath, int bodyWidth, int contentY)
        {
            var picture = new PictureBox
            {
                Location = new Point(10, contentY),
                Size = new Size(bodyWidth, 180),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = AppColors.Background,
                BorderStyle = BorderStyle.FixedSingle
            };

            var loadingLabel = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Đang tải hình ảnh...",
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.Gray
            };
            picture.Controls.Add(loadingLabel);
            picture.Disposed += (s, e) => picture.Image?.Dispose(); //Giải phóng ảnh khi khung ảnh bị hủy.
            bubble.Controls.Add(picture);

            _ = LoadMessageImageAsync(picture, loadingLabel, filePath);
            return contentY + 186;
        }
        //Tạo linklabel nếu tin nhắn là file
        private int AddFileContent(Panel bubble, string filePath, string fileName, Font bodyFont, int bodyWidth, int contentY)
        {
            var fileLink = new LinkLabel
            {
                AutoSize = false,
                Text = "📎  " + fileName,
                Location = new Point(10, contentY),
                Size = new Size(bodyWidth, 46),
                Font = (Font)bodyFont.Clone(), //Dùng bản sao vì bodyFont sẽ bị giải phóng khi AddMessage kết thúc.
                TextAlign = ContentAlignment.MiddleLeft,
                LinkColor = AppColors.Primary,
                ActiveLinkColor = AppColors.PrimaryHover,
                LinkBehavior = LinkBehavior.HoverUnderline,
                AutoEllipsis = true
            };
            fileLink.LinkClicked += async (s, e) => await DownloadFileAsync(filePath, fileName);
            bubble.Controls.Add(fileLink);

            return contentY + 50;
        }
        //Chiều rộng 1 dòng = chiều rộng khung trừ thanh cuộn trừ 18px, tối thiểu 240
        private int GetRowWidth() =>
            Math.Max(240, flow.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 18);
        //Xác định vị trí bong bóng chat 
        private static int BubbleX(bool isMine, int rowWidth, int bubbleWidth, int avatarWidth) =>
            isMine ? rowWidth - bubbleWidth - avatarWidth - Gap - 8 : avatarWidth + Gap + 8;
        //Xác định vị trí nút thao tác/xóa nằm bên cạnh bong bóng, phía đối diện avatar
        private static int DeleteX(bool isMine, int bubbleX, int bubbleWidth, int deleteWidth) =>
            isMine ? bubbleX - Gap - deleteWidth : bubbleX + bubbleWidth + Gap;
        //Xác định file ảnh hay không   
        private static bool IsImageFile(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return false;
            string ext = Path.GetExtension(fileName).ToLowerInvariant();
            return ext is ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".webp";
        }
        //Lấy chữ cái viết tắt từ tên hiển thị
        private static string GetInitials(string displayName)
        {
            string[] parts = displayName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1)
                return (parts[0][0].ToString() + parts[^1][0]).ToUpperInvariant();
            return displayName.Length == 0 ? "?" : displayName.Substring(0, 1).ToUpperInvariant();
        }

        //Tải ảnh từ WebService 
        private async Task LoadMessageImageAsync(PictureBox picture, Label loadingLabel, string filePath)
        {
            try
            {
                Image image = await ApiClientManager.Api.DownloadImageAsync(filePath);
                if (flow.IsDisposed || picture.IsDisposed)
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
                    loadingLabel.ForeColor = AppColors.Danger;
                }
            }
        }

        //Tải ảnh avatar 
        private async Task LoadAvatarAsync(PictureBox picture, Label initials, string path)
        {
            try
            {
                if (!avatarCache.TryGetValue(path, out Image? image))
                {
                    image = await ApiClientManager.Api.DownloadImageAsync(path);
                    if (flow.IsDisposed || picture.IsDisposed)
                    {
                        image.Dispose();
                        return;
                    }
                    avatarCache[path] = image;
                }

                if (!flow.IsDisposed && !picture.IsDisposed)
                {
                    picture.Image = image;
                    initials.Visible = false;
                }
            }
            catch
            {
                // Giữ avatar chữ cái nếu không tải được ảnh.
            }
        }
        //Tải từ WebService về máy
        private static async Task DownloadFileAsync(string filePath, string fileName)
        {
            try
            {
                using var dialog = new SaveFileDialog
                {
                    Title = "Lưu tệp đính kèm",
                    FileName = Path.GetFileName(fileName),
                    Filter = "Tất cả tệp|*.*",
                    OverwritePrompt = true
                };
                if (dialog.ShowDialog() != DialogResult.OK) return;

                byte[] data = await ApiClientManager.Api.DownloadFileAsync(filePath);
                await File.WriteAllBytesAsync(dialog.FileName, data);

                MessageBox.Show("Tải tệp thành công!\n" + dialog.FileName, "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể tải tệp.\n" + ex.Message, "Lỗi tải tệp",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Color MauAvatar(string id)
        {
            int sum = 0;
            foreach (char c in id) sum += c;
            return MauAvatarList[sum % MauAvatarList.Length];
        }
    }
}
