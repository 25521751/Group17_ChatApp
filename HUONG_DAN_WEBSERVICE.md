# WebService + Database cho Zalu (Nhóm 17)

Làm theo kiến trúc trong nội dung thuyết trình (mục 1.3):

```
ClientForm (WinForms)  ──HTTP + JSON──▶  WebService (ASP.NET Core Web API)  ──ADO.NET──▶  SQL Server (ZaluChat)
```

Phần mới được viết để khớp với code đang có trên GitHub:

| Code hiện có | Trong WebService / Database |
|---|---|
| `UserAccount` (Username, Email, DisplayName, PasswordSalt, PasswordHash) | Bảng `Users`, đúng tên cột |
| `AccountService.Register/Login`: luật username 3–32 ký tự, mật khẩu 8–128 ký tự, PBKDF2 100.000 vòng, salt 16 byte | `Infrastructure/Rules` + `PasswordHasher`, cùng luật; WebService băm mạnh hơn (PBKDF2-SHA256 600.000 vòng) và vẫn nhận mật khẩu băm kiểu cũ |
| Mã kết quả `USERNAME_EXISTS`, `INVALID_CREDENTIALS`, `INVALID_PASSWORD`… | Trả về trong JSON `{"code": "...", "message": "..."}` |
| `ChatRoom` + `ChatRoomType` (Global, Group, Private), phòng `GLOBAL` "Nhóm chat tổng" | Bảng `ChatRooms` + `RoomMembers`; đăng ký/đăng nhập tự vào `GLOBAL` |
| `UserSession` (Username, LoginAt) | Bảng `Sessions` (token đăng nhập) |
| `ChatClientManager.Client` | `ApiClientManager.Api` (thêm file `ClientForm/ApiClient.cs`) |

## Thêm vào repo

Chép vào thư mục gốc repo `Group17_ChatApp`:

```
Group17_ChatApp/
├── ChatappZalu.slnx              (đã thêm dòng WebService/WebService.csproj)
├── ClientForm/
│   └── ApiClient.cs              ← MỚI: gọi WebService từ WinForms
├── Server/                       (giữ nguyên)
├── Database/
│   ├── ZaluChat.sql              ← MỚI: tạo database + 6 bảng
│   ├── CapNhat_ResetOtp.sql      ← cập nhật database cũ, không mất dữ liệu
│   └── ZaluChat_AppUser.sql      ← login zalu_app quyền tối thiểu cho WebService
├── WebService/                   ← MỚI: project ASP.NET Core Web API
├── Postman/
│   └── ZaluChat.postman_collection.json   ← MỚI: kiểm thử API
└── HUONG_DAN_WEBSERVICE.md
```

## Chạy thử

1. **Tạo database:** mở `Database/ZaluChat.sql` trong SSMS rồi nhấn **Execute (F5)**.
   **Đã có database từ bản cũ?** Đừng chạy lại file này (sẽ xoá hết dữ liệu), hãy chạy `Database/CapNhat_ResetOtp.sql`.
2. **Tạo tài khoản SQL quyền tối thiểu:** mở `Database/ZaluChat_AppUser.sql`, đổi `@AppPassword`, rồi Execute (F5) bằng tài khoản quản trị.
   Script tạo login `zalu_app` chỉ có quyền SELECT/INSERT/UPDATE/DELETE đúng những bảng, cột mà API dùng
   (không DDL, không xoá Users/Messages, không phải sysadmin). WebService **không** dùng `sa` hay đăng nhập Windows nữa.
   SQL Server phải bật chế độ đăng nhập **SQL Server and Windows Authentication** (SSMS → Properties của server → Security).
3. **Chuỗi kết nối:** `WebService/appsettings.json` đã trỏ tới `User Id=zalu_app` nhưng để trống mật khẩu.
   Đặt chuỗi kết nối đầy đủ bằng user-secrets (không bị commit lên git):
   ```bash
   cd WebService
   dotnet user-secrets set "ConnectionStrings:ZaluChat" "Server=localhost;Database=ZaluChat;User Id=zalu_app;Password=<mật khẩu ở bước 2>;TrustServerCertificate=True"
   ```
   - SQL Express: đổi `Server=localhost` thành `Server=localhost\SQLEXPRESS`.
   - Khi chạy ngoài môi trường Development: đặt biến môi trường `ConnectionStrings__ZaluChat` thay cho user-secrets.
   - Khi thêm câu SQL mới vào code, nhớ cấp thêm đúng quyền đó trong `ZaluChat_AppUser.sql`.
4. **Chạy WebService:** trong Visual Studio chuột phải `WebService` → **Set as Startup Project** → F5. Hoặc mở terminal:
   ```bash
   cd WebService
   dotnet run
   ```
   Lần đầu sẽ tự tạo tài khoản mẫu **alice / bob / carol**, mật khẩu **12345678**, đã là bạn bè, có nhóm "Nhóm đồ án NT106".
5. **Thử bằng Postman:** Import `Postman/ZaluChat.postman_collection.json` → gửi **1. Tài khoản → Đăng nhập (alice)** trước. Token tự lưu vào biến `{{token}}`, các yêu cầu khác dùng được ngay.

Máy khác trong LAN gọi API qua `http://<IP máy chạy WebService>:5000` (mở cổng 5000 trên Windows Firewall).

## Bảo mật theo OWASP Top 10:2025

| Nhóm | Đã làm | Ở đâu |
|---|---|---|
| A01 Broken Access Control | Tài khoản SQL quyền tối thiểu. Tệp chat chỉ thành viên phòng tải được, tin đã xoá thì không tải được nữa | `Database/ZaluChat_AppUser.sql`, `UploadPath` và `UploadAccessMiddleware` trong `Infrastructure/Infrastructure.cs` |
| A02 Security Misconfiguration | Tài khoản mẫu chỉ được tạo ở Development; cảnh báo khi còn mật khẩu mặc định | `Data/DemoData.cs` |
| A04 Cryptographic Failures | Mật khẩu: PBKDF2-SHA256 600.000 vòng, tự nâng cấp tài khoản cũ. Token lưu bằng SHA-256, mã OTP lưu bằng HMAC-SHA256 | `PasswordHasher`, `Infrastructure/SecretHasher.cs` |
| A05 Injection | Mọi câu SQL dùng tham số | `Data/Db.cs` |
| A06 Insecure Design | Không gửi được tin giả thông báo hệ thống. Chỉ nhận loại tệp trong danh sách cho phép, kiểm tra cả nội dung | `Infrastructure/Infrastructure.cs` (`Rules.Message`), `Infrastructure/UploadRules.cs` |
| A07 Authentication Failures | Sai mật khẩu 5 lần: khoá đăng nhập tài khoản đó 15 phút. Sai mã OTP 5 lần: huỷ mã và khoá 10 phút. Xin mã tối đa 3 lần/15 phút, 10 lần/ngày. `/api/auth/...` tối đa 30 yêu cầu/phút mỗi IP | `AuthController.cs`, `Infrastructure/AttemptLimiter.cs`, `Program.cs` |
| A09 Logging & Alerting | Log `Security`: đăng nhập, đổi/đặt lại mật khẩu, đổi email, bị chặn (không ghi mật khẩu, token, mã) | `Infrastructure/SecurityLog.cs` |
| A10 Exceptional Conditions | Lỗi gửi email không làm thay đổi câu trả lời của "quên mật khẩu" | `EmailSender.SendInBackground` |

Vượt giới hạn thì API trả về HTTP 429 với `TOO_MANY_ATTEMPTS`, `TOO_MANY_REQUESTS` hoặc `RATE_LIMITED`. Bộ đếm đăng nhập và số lần xin mã nằm trong bộ nhớ, khởi động lại WebService là đếm lại từ đầu; số lần sai OTP lưu trong bảng `Users`.

Lưu ý khi cập nhật từ bản cũ: không phải chạy script SQL nào. Mọi người phải đăng nhập lại một lần vì token cũ lưu nguyên văn không còn dùng được. Mật khẩu cũ vẫn đúng và được băm lại khi đăng nhập; sau đó tài khoản **không đăng nhập được bằng bản WebService cũ**.

## Cơ sở dữ liệu (6 bảng)

```mermaid
erDiagram
    Users ||--o{ Sessions : "đăng nhập"
    Users ||--o{ Friendships : "gửi / nhận lời mời"
    Users ||--o{ RoomMembers : "tham gia"
    ChatRooms ||--o{ RoomMembers : "gồm"
    ChatRooms ||--o{ Messages : "chứa"
    Users ||--o{ Messages : "gửi"

    Users {
        varchar Username PK
        varchar Email UK
        nvarchar DisplayName
        varbinary PasswordSalt
        varbinary PasswordHash
        nvarchar Bio
        nvarchar AvatarPath
        datetime2 LastSeen
        char ResetCode
        int ResetAttempts
        datetime2 ResetLockedUntil
    }
    Sessions {
        char Token PK
        varchar Username FK
        nvarchar Device
        datetime2 LoginAt
        datetime2 ExpiresAt
    }
    Friendships {
        varchar FromUser PK,FK
        varchar ToUser PK,FK
        varchar Status "PENDING | ACCEPTED"
    }
    ChatRooms {
        varchar RoomId PK "GLOBAL, GROUP_xxx, PRIVATE_a_b"
        nvarchar RoomName
        varchar RoomType "Global | Group | Private"
        nvarchar AvatarPath
    }
    RoomMembers {
        varchar RoomId PK,FK
        varchar Username PK,FK
        bit IsAdmin
    }
    Messages {
        bigint MessageId PK
        varchar RoomId FK
        varchar Sender FK
        nvarchar Content
        nvarchar FilePath
        bit IsDeleted
        datetime2 SentAt
    }
```

## Các API (ứng với 6 nhóm chức năng)

Mọi yêu cầu (trừ đăng ký, đăng nhập, quên mật khẩu) phải có header `Authorization: Bearer <token>`. Lỗi trả về dạng `{"code":"USERNAME_EXISTS","message":"Tên đăng nhập đã tồn tại."}`.

| Nhóm chức năng | Phương thức | Đường dẫn | Dữ liệu gửi |
|---|---|---|---|
| **1. Tài khoản** | POST | `/api/auth/register` | `{username, email, password, displayName?}` |
| | POST | `/api/auth/login` | `{username, password, device?}` → `{token, username, displayName, email}` |
| | POST | `/api/auth/logout` | |
| | POST | `/api/auth/forgot-password` | `{email}`, mã 6 số gửi qua email (chưa cấu hình SMTP thì in ra console) |
| | POST | `/api/auth/reset-password` | `{email, code, newPassword}` |
| | PUT | `/api/auth/password` | `{oldPassword, newPassword}` |
| | PUT | `/api/users/me` | `{displayName, bio}` |
| **2. Bạn bè** | GET | `/api/users/search?q=` | kèm quan hệ: FRIEND / SENT / RECEIVED / NONE |
| | POST | `/api/friends/requests/{username}` | gửi lời mời |
| | POST | `/api/friends/requests/{username}/accept` | chấp nhận |
| | DELETE | `/api/friends/requests/{username}` | từ chối / huỷ lời mời |
| | GET | `/api/friends` | danh sách bạn (Online trước) |
| | DELETE | `/api/friends/{username}` | xoá bạn |
| **3. Tin nhắn** | GET | `/api/rooms/{roomId}/messages` | `?afterId=` tin mới, `?beforeId=` tin cũ |
| | POST | `/api/rooms/{roomId}/messages` | `{content}` |
| | POST | `/api/rooms/{roomId}/files` | form-data `file`, `content?` (hình ảnh / tệp) |
| | DELETE | `/api/messages/{messageId}` | xoá tin của mình |
| **4. Nhóm chat** | GET | `/api/rooms` | các phòng của tôi + tin cuối |
| | POST | `/api/rooms/group` | `{roomName, members: [...]}` |
| | POST | `/api/rooms/private/{username}` | mở chat riêng |
| | PUT | `/api/rooms/{roomId}/name` | `{roomName}` (trưởng nhóm) |
| | POST | `/api/rooms/{roomId}/members` | `{username}` (trưởng nhóm) |
| | DELETE | `/api/rooms/{roomId}/members/{username}` | (trưởng nhóm) |
| | POST | `/api/rooms/{roomId}/leave` | rời nhóm |
| **5. Trạng thái** | POST | `/api/users/me/heartbeat` | gọi 30 giây/lần; Online = gọi API trong 60 giây gần nhất |
| **6. Cài đặt** | POST | `/api/users/me/avatar` | form-data `file` |
| | PUT | `/api/users/me/email` | `{newEmail, password}` |
| | GET | `/api/auth/sessions` | các thiết bị đang đăng nhập |
| | DELETE | `/api/auth/sessions/others` | đăng xuất thiết bị khác |

## Nối vào ClientForm

`ClientForm/ApiClient.cs` có sẵn hàm cho từng API. Ví dụ sửa `Login.cs`, thay cho `ConnectAsync` + `SendLineAsync("LOGIN|...")`:

```csharp
private async void btn_Login_Click(object sender, EventArgs e)
{
    btn_Login.Enabled = false;
    try
    {
        var me = await ApiClientManager.Api.LoginAsync(txtb_Username.Text.Trim(), txtbox_Password.Text);
        MessageBox.Show("Đăng nhập thành công!", "Zalu");
        Hide();
        new GiaoDien().ShowDialog();
        Close();
    }
    catch (ApiException ex)
    {
        string message = ex.Code switch
        {
            "INVALID_CREDENTIALS" => "Sai tên đăng nhập hoặc mật khẩu.",
            "CANNOT_CONNECT" => "Không kết nối được máy chủ.",
            _ => ex.Message
        };
        MessageBox.Show(message, "Zalu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
    finally
    {
        btn_Login.Enabled = true;
    }
}
```

`Register.cs`: `await ApiClientManager.Api.RegisterAsync(username, email, password);` và bắt `ApiException` với `ex.Code` là `USERNAME_EXISTS`, `EMAIL_EXISTS`, `INVALID_USERNAME`, `INVALID_PASSWORD`… như `switch` đang có.

**Nhận tin nhắn mới:** Web API chỉ trả lời khi được hỏi, nên `GiaoDien` dùng `System.Windows.Forms.Timer` hỏi định kỳ (polling):

```csharp
private string currentRoomId = "GLOBAL";
private long lastMessageId = 0;
private readonly System.Windows.Forms.Timer pollTimer = new() { Interval = 1500 };    // 1,5 giây
private readonly System.Windows.Forms.Timer heartbeatTimer = new() { Interval = 30000 };

private async Task OpenRoomAsync(string roomId)
{
    currentRoomId = roomId;
    var messages = await ApiClientManager.Api.GetLatestMessagesAsync(roomId);
    // hiển thị messages ...
    lastMessageId = messages.Count > 0 ? messages[^1].MessageId : 0;
}

// Trong constructor GiaoDien:
//   pollTimer.Tick += async (s, e) => await PollAsync();      pollTimer.Start();
//   heartbeatTimer.Tick += async (s, e) => await ApiClientManager.Api.HeartbeatAsync();   heartbeatTimer.Start();
private async Task PollAsync()
{
    pollTimer.Stop();
    try
    {
        var newMessages = await ApiClientManager.Api.GetNewMessagesAsync(currentRoomId, lastMessageId);
        foreach (var m in newMessages)
        {
            // thêm m.SenderName + ": " + m.Content vào khung chat
            lastMessageId = m.MessageId;
        }
    }
    catch (ApiException) { /* mất mạng: lần sau thử lại */ }
    finally { pollTimer.Start(); }
}
```

Timer của WinForms chạy trên luồng giao diện, nên cập nhật control trực tiếp được, không cần `Invoke`.

## Ghi chú

- Project `Server/` (TCP) vẫn giữ nguyên để tham khảo; WebService là phần thay thế theo kiến trúc đã trình bày.
- Ảnh và tệp lưu tại `WebService/wwwroot/uploads/`; đường dẫn trả về dạng `/uploads/files/abc.png`, ghép với `ApiClient.FileUrl(...)` để hiển thị.
  Mọi đường dẫn `/uploads/...` đều cần header `Authorization: Bearer <token>`; tệp trong `/uploads/files/` chỉ thành viên của phòng chứa tin nhắn đó tải được (tin đã xoá thì trả 404).
- Thời gian dùng giờ của máy SQL Server (`SYSDATETIME()`).
- Muốn tin đến tức thời thay vì polling: có thể thêm SignalR sau, các API hiện có không phải sửa.
