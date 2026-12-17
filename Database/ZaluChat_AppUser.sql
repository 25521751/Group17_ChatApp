/* =====================================================================
   TÀI KHOẢN SQL CHO WEBSERVICE - NGUYÊN TẮC QUYỀN TỐI THIỂU (least privilege)
   ---------------------------------------------------------------------
   WebService KHÔNG đăng nhập bằng sa / Windows (sysadmin) nữa mà dùng
   login riêng "zalu_app", chỉ được làm đúng những việc mà code cần:
     - Không tạo/xoá/sửa bảng (không DDL), không EXECUTE, không vào database khác.
     - Chỉ được UPDATE những cột mà controller thật sự cập nhật.
     - Không được xoá Users và Messages (xoá tin chỉ đánh dấu IsDeleted).
   Muốn thêm câu SQL mới trong code -> thêm đúng quyền đó vào đây.

   Cách chạy: chạy Database/ZaluChat.sql trước, sau đó ĐỔI MẬT KHẨU ở
   dòng @AppPassword bên dưới rồi chạy file này trong SSMS (F5) bằng tài
   khoản quản trị. Chạy lại nhiều lần không lỗi (đổi mật khẩu, cấp lại quyền).
   ===================================================================== */

USE master;
GO

DECLARE @AppPassword NVARCHAR(128) = N'DOI_MAT_KHAU_NAY';   -- <== ĐỔI TRƯỚC KHI CHẠY

IF @AppPassword = N'DOI_MAT_KHAU_NAY'
BEGIN
    RAISERROR(N'Hãy đổi @AppPassword trước khi chạy script.', 16, 1);
    SET NOEXEC ON;   -- dừng toàn bộ phần còn lại của script
END

DECLARE @sql NVARCHAR(MAX);
IF SUSER_ID('zalu_app') IS NULL
    SET @sql = N'CREATE LOGIN zalu_app WITH PASSWORD = ' + QUOTENAME(@AppPassword, '''') +
               N', DEFAULT_DATABASE = ZaluChat, CHECK_POLICY = ON, CHECK_EXPIRATION = OFF;';
ELSE
    SET @sql = N'ALTER LOGIN zalu_app WITH PASSWORD = ' + QUOTENAME(@AppPassword, '''') + N';';
EXEC (@sql);
GO

USE ZaluChat;
GO

IF USER_ID('zalu_app') IS NULL
    CREATE USER zalu_app FOR LOGIN zalu_app WITH DEFAULT_SCHEMA = dbo;

-- Quyền gom vào role để dễ xem/thu hồi; user chỉ là thành viên của role này
-- (KHÔNG thêm vào db_owner, db_datawriter, db_datareader, db_ddladmin...).
IF DATABASE_PRINCIPAL_ID('zalu_app_role') IS NULL
    CREATE ROLE zalu_app_role;
ALTER ROLE zalu_app_role ADD MEMBER zalu_app;
GO

-- Users: đăng ký, đăng nhập, sửa hồ sơ, đổi email/mật khẩu, quên mật khẩu. Không xoá tài khoản.
GRANT SELECT, INSERT ON dbo.Users TO zalu_app_role;
GRANT UPDATE ON dbo.Users (DisplayName, Bio, Email, AvatarPath, LastSeen,
                           PasswordSalt, PasswordHash, ResetCode, ResetCodeExpires,
                           ResetAttempts, ResetLockedUntil) TO zalu_app_role;

-- Sessions: tạo khi đăng nhập, xoá khi đăng xuất / đổi mật khẩu. Không sửa.
GRANT SELECT, INSERT, DELETE ON dbo.Sessions TO zalu_app_role;

-- Friendships: gửi / chấp nhận / từ chối lời mời, xoá bạn.
GRANT SELECT, INSERT, DELETE ON dbo.Friendships TO zalu_app_role;
GRANT UPDATE ON dbo.Friendships (Status) TO zalu_app_role;

-- ChatRooms: tạo phòng, đổi tên / ảnh nhóm, xoá nhóm khi không còn ai.
GRANT SELECT, INSERT, DELETE ON dbo.ChatRooms TO zalu_app_role;
GRANT UPDATE ON dbo.ChatRooms (RoomName, AvatarPath) TO zalu_app_role;

-- RoomMembers: thêm / rời / xoá thành viên, chuyển quyền trưởng nhóm.
GRANT SELECT, INSERT, DELETE ON dbo.RoomMembers TO zalu_app_role;
GRANT UPDATE ON dbo.RoomMembers (IsAdmin) TO zalu_app_role;

-- Messages: gửi, đọc lịch sử, thu hồi (chỉ đánh dấu IsDeleted). Không DELETE, không sửa nội dung.
-- (Khi xoá ChatRooms, ON DELETE CASCADE tự xoá tin nhắn; SQL Server không kiểm tra quyền cho thao tác cascade.)
GRANT SELECT, INSERT ON dbo.Messages TO zalu_app_role;
GRANT UPDATE ON dbo.Messages (IsDeleted) TO zalu_app_role;
GO

SET NOEXEC OFF;
GO

-- Kiểm tra lại quyền đã cấp:
-- SELECT pr.name, pe.permission_name, OBJECT_NAME(pe.major_id) AS [table], COL_NAME(pe.major_id, pe.minor_id) AS [column]
-- FROM sys.database_permissions pe JOIN sys.database_principals pr ON pe.grantee_principal_id = pr.principal_id
-- WHERE pr.name = 'zalu_app_role' ORDER BY [table], permission_name;
