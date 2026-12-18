/* =====================================================================
   CẬP NHẬT DATABASE ĐANG CÓ (không mất dữ liệu)
   Dành cho máy đã tạo ZaluChat từ bản cũ: thêm cột khoá OTP và chỉ mục
   kiểm tra quyền tải tệp. Máy mới chỉ cần chạy ZaluChat.sql, không cần file này.

   Thứ tự: dừng WebService -> chạy file này -> chạy ZaluChat_AppUser.sql.
   Chạy lại nhiều lần không lỗi.
   ===================================================================== */
USE ZaluChat;
GO
SET QUOTED_IDENTIFIER ON;   -- chỉ mục có điều kiện (WHERE) cần tuỳ chọn này
SET ANSI_NULLS ON;
GO

IF COL_LENGTH('dbo.Users', 'ResetAttempts') IS NULL
    ALTER TABLE dbo.Users ADD ResetAttempts INT NOT NULL DEFAULT 0;

IF COL_LENGTH('dbo.Users', 'ResetLockedUntil') IS NULL
    ALTER TABLE dbo.Users ADD ResetLockedUntil DATETIME2 NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = 'IX_Messages_FilePath' AND object_id = OBJECT_ID('dbo.Messages'))
    CREATE INDEX IX_Messages_FilePath ON dbo.Messages(FilePath) WHERE FilePath IS NOT NULL;
GO
