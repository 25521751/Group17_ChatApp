namespace WebService.Infrastructure;

/// <summary>
/// Loại tệp được phép tải lên (OWASP A06). Dùng danh sách CHO PHÉP thay vì danh sách cấm:
/// danh sách cấm luôn sót (.html, .js, .jar, .lnk...). Muốn cho thêm loại nào thì thêm đuôi vào đây.
/// </summary>
public static class UploadRules
{
    private static readonly HashSet<string> Images = new() { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp" };

    private static readonly HashSet<string> Others = new()
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".csv",   // tài liệu
        ".zip", ".rar", ".7z",                                                       // tệp nén
        ".mp3", ".wav", ".m4a", ".mp4", ".mov", ".avi", ".mkv"                       // âm thanh, video
    };

    public static bool IsAllowed(string extension) => Images.Contains(extension) || Others.Contains(extension);

    /// <summary>Kiểm tra đuôi và vài byte đầu của tệp, vì đổi tên virus.exe thành anh.png rất dễ.</summary>
    public static void Check(IFormFile file, string extension, bool imagesOnly)
    {
        if (imagesOnly && !Images.Contains(extension))
            throw ApiError.BadRequest("NOT_IMAGE", "Chỉ nhận ảnh PNG, JPG, GIF, BMP, WEBP.");
        if (!IsAllowed(extension))
            throw ApiError.BadRequest("FILE_NOT_ALLOWED", "Loại tệp này không được gửi. Chỉ nhận ảnh, tài liệu, tệp nén, âm thanh và video.");

        var buffer = new byte[12];
        int length;
        using (var stream = file.OpenReadStream())
            length = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
        var head = buffer.AsSpan(0, length);

        if (Images.Contains(extension) && !IsImage(head))
            throw ApiError.BadRequest("NOT_IMAGE", "Nội dung tệp không phải là ảnh.");
        if (extension == ".pdf" && !head.StartsWith("%PDF-"u8) || IsExecutable(head))
            throw ApiError.BadRequest("FILE_NOT_ALLOWED", "Nội dung tệp không khớp với loại tệp.");
    }

    // Không bắt đuôi phải khớp đúng định dạng: ảnh PNG mang tên .jpg rất phổ biến và vô hại
    private static bool IsImage(ReadOnlySpan<byte> head) =>
        head.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }) ||   // PNG
        head.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }) ||                                 // JPEG
        head.StartsWith("GIF8"u8) ||
        head.StartsWith("BM"u8) ||
        (head.Length >= 12 && head.StartsWith("RIFF"u8) && head[8..12].SequenceEqual("WEBP"u8));

    private static bool IsExecutable(ReadOnlySpan<byte> head) =>
        head.StartsWith(new byte[] { 0x4D, 0x5A, 0x90, 0x00 }) ||   // .exe, .dll của Windows
        head.StartsWith(new byte[] { 0x7F, 0x45, 0x4C, 0x46 });     // chương trình Linux (ELF)
}
