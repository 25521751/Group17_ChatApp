/* =====================================================================
   PHÂN QUYỀN TỐI THIỂU (LEAST PRIVILEGE) CHO WEBSERVICE - Nhóm 17
   WebService đăng nhập bằng tài khoản riêng "zaluchat_app", chỉ có đúng
   những quyền mà các câu SQL trong WebService cần. Không dùng sa / db_owner.

   Cách chạy (bằng tài khoản quản trị, trong SSMS):
     1. Chạy ZaluChat.sql trước để có database và bảng.
     2. Điền mật khẩu vào @MatKhau bên dưới rồi nhấn F5.
     3. KHÔNG lưu / commit file này khi đang có mật khẩu thật.

   Chạy lại ZaluChat.sql sẽ xoá bảng, mất luôn quyền trên bảng
   -> phải chạy lại file này (login đã có thì không cần điền mật khẩu).
   ===================================================================== */
USE ZaluChat;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @MatKhau NVARCHAR(128) = N'';   -- <-- điền mật khẩu mạnh vào đây

IF DB_NAME() <> N'ZaluChat'
    THROW 50001, N'Chưa có database ZaluChat. Hãy chạy ZaluChat.sql trước.', 1;

-- 1. LOGIN (cấp server): chỉ để đăng nhập, không có server role nào
IF SUSER_ID(N'zaluchat_app') IS NULL
BEGIN
    IF @MatKhau = N''
        THROW 50002, N'Chưa điền @MatKhau cho login zaluchat_app.', 1;

    -- CREATE LOGIN không nhận biến nên phải ghép chuỗi; dấu nháy được nhân đôi
    DECLARE @sql NVARCHAR(MAX) =
        N'CREATE LOGIN zaluchat_app WITH PASSWORD = N''' + REPLACE(@MatKhau, N'''', N'''''') +
        N''', DEFAULT_DATABASE = ZaluChat, CHECK_POLICY = ON;';
    EXEC (@sql);
END;

-- 2. USER (cấp database) và ROLE chứa quyền
IF DATABASE_PRINCIPAL_ID(N'zaluchat_app') IS NULL
    CREATE USER zaluchat_app FOR LOGIN zaluchat_app;
ELSE
    ALTER USER zaluchat_app WITH LOGIN = zaluchat_app;   -- nối lại khi login được tạo mới

IF DATABASE_PRINCIPAL_ID(N'zaluchat_webservice') IS NULL
    CREATE ROLE zaluchat_webservice;

ALTER ROLE zaluchat_webservice ADD MEMBER zaluchat_app;

-- 3. QUYỀN: UPDATE chỉ trên đúng các cột mà API sửa
-- Users: không DELETE; không sửa được Username, CreatedAt
GRANT SELECT, INSERT ON dbo.Users TO zaluchat_webservice;
GRANT UPDATE (Email, DisplayName, PasswordSalt, PasswordHash, Bio, AvatarPath,
              LastSeen, ResetCode, ResetCodeExpires)
    ON dbo.Users TO zaluchat_webservice;

-- Sessions: đăng nhập = INSERT, đăng xuất = DELETE, không có UPDATE
GRANT SELECT, INSERT, DELETE ON dbo.Sessions TO zaluchat_webservice;

-- Friendships: chấp nhận lời mời chỉ đổi Status
GRANT SELECT, INSERT, DELETE ON dbo.Friendships TO zaluchat_webservice;
GRANT UPDATE (Status) ON dbo.Friendships TO zaluchat_webservice;

-- ChatRooms: đổi tên, đổi ảnh nhóm; DELETE khi xoá nhóm
GRANT SELECT, INSERT, DELETE ON dbo.ChatRooms TO zaluchat_webservice;
GRANT UPDATE (RoomName, AvatarPath) ON dbo.ChatRooms TO zaluchat_webservice;

-- RoomMembers: chuyển quyền trưởng nhóm chỉ đổi IsAdmin
GRANT SELECT, INSERT, DELETE ON dbo.RoomMembers TO zaluchat_webservice;
GRANT UPDATE (IsAdmin) ON dbo.RoomMembers TO zaluchat_webservice;

-- Messages: xoá tin = đánh dấu IsDeleted; không DELETE, không sửa nội dung.
-- (Xoá nhóm vẫn xoá tin nhờ ON DELETE CASCADE từ ChatRooms.)
GRANT SELECT, INSERT ON dbo.Messages TO zaluchat_webservice;
GRANT UPDATE (IsDeleted) ON dbo.Messages TO zaluchat_webservice;

-- Login SQL chỉ dùng được khi server bật Mixed Mode
IF CAST(SERVERPROPERTY('IsIntegratedSecurityOnly') AS INT) = 1
    PRINT N'CHÚ Ý: server đang chỉ cho đăng nhập Windows. Bật "SQL Server and Windows Authentication mode" rồi khởi động lại SQL Server.';
GO

-- 4. KIỂM TRA: cột DuocPhep phải bằng cột MongDoi
EXECUTE AS USER = 'zaluchat_app';
SELECT t.ThaoTac, t.MongDoi, t.DuocPhep
FROM (VALUES
    (N'Đọc Users',                   1, HAS_PERMS_BY_NAME('dbo.Users', 'OBJECT', 'SELECT')),
    (N'Gửi tin nhắn',                1, HAS_PERMS_BY_NAME('dbo.Messages', 'OBJECT', 'INSERT')),
    (N'Đánh dấu xoá tin',            1, HAS_PERMS_BY_NAME('dbo.Messages', 'OBJECT', 'UPDATE', 'IsDeleted', 'COLUMN')),
    (N'Sửa nội dung tin',            0, HAS_PERMS_BY_NAME('dbo.Messages', 'OBJECT', 'UPDATE', 'Content', 'COLUMN')),
    (N'Xoá hẳn tin nhắn',            0, HAS_PERMS_BY_NAME('dbo.Messages', 'OBJECT', 'DELETE')),
    (N'Xoá tài khoản',               0, HAS_PERMS_BY_NAME('dbo.Users', 'OBJECT', 'DELETE')),
    (N'Sửa cấu trúc / DROP Users',   0, HAS_PERMS_BY_NAME('dbo.Users', 'OBJECT', 'ALTER')),
    (N'Tạo bảng mới',                0, HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'CREATE TABLE'))
) AS t (ThaoTac, MongDoi, DuocPhep);
REVERT;
GO
