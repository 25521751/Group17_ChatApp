using System.Security.Cryptography;
using System.Text;

namespace WebService.Infrastructure;

/// <summary>
/// Không lưu token và mã OTP nguyên văn trong database (OWASP A04): người đọc được database
/// (bản sao lưu, SQL injection...) không dùng chúng để đăng nhập hay đổi mật khẩu được.
/// </summary>
public static class SecretHasher
{
    private const string Base32 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    // Khoá chỉ nằm trong bộ nhớ, tạo mới mỗi lần chạy: khởi động lại WebService thì mã OTP đang chờ hết hiệu lực
    private static readonly byte[] ResetCodeKey = RandomNumberGenerator.GetBytes(32);

    /// <summary>Token ngẫu nhiên 256 bit gửi cho client.</summary>
    public static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

    /// <summary>
    /// Giá trị lưu ở Sessions.Token: 128 bit đầu của SHA-256, vừa cột CHAR(32).
    /// Không cần salt hay băm chậm như mật khẩu vì token là số ngẫu nhiên 256 bit, không đoán được.
    /// </summary>
    public static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)), 0, 16).ToLowerInvariant();

    /// <summary>
    /// Giá trị lưu ở Users.ResetCode (CHAR(6)). Mã OTP chỉ có 1 triệu khả năng nên băm thường sẽ bị dò ra ngay;
    /// HMAC cần thêm khoá bí mật không nằm trong database. Gắn với username để không dùng lẫn giữa các tài khoản.
    /// </summary>
    public static string HashResetCode(string username, string code)
    {
        var mac = HMACSHA256.HashData(ResetCodeKey, Encoding.UTF8.GetBytes(username.ToLowerInvariant() + "\n" + code));
        return string.Concat(mac.Take(6).Select(b => Base32[b % 32]));
    }
}
