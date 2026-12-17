namespace WebService.Infrastructure;

/// <summary>
/// Đếm số lần thử theo khoá (tài khoản, email) để chống dò mật khẩu và mã OTP (OWASP A07).
/// Lưu trong bộ nhớ: đủ cho một server; khởi động lại WebService thì đếm lại từ đầu.
/// </summary>
public class AttemptLimiter
{
    private sealed class Entry
    {
        public int Count;
        public DateTime ExpiresAt;
    }

    private readonly Dictionary<string, Entry> _entries = new();
    private readonly object _lock = new();
    private DateTime _nextCleanup = DateTime.UtcNow;

    /// <summary>
    /// Giữ trước một lượt thử; false nếu đã hết lượt. Phải gọi TRƯỚC khi kiểm tra mật khẩu / mã:
    /// nếu kiểm tra xong mới đếm thì gửi hàng loạt yêu cầu cùng lúc sẽ vượt được giới hạn.
    /// </summary>
    public bool TryAcquire(string key, int limit, TimeSpan window)
    {
        lock (_lock)
        {
            var now = DateTime.UtcNow;
            if (now >= _nextCleanup)
            {
                foreach (var old in _entries.Where(e => e.Value.ExpiresAt <= now).Select(e => e.Key).ToList())
                    _entries.Remove(old);
                _nextCleanup = now.AddMinutes(1);
            }

            if (!_entries.TryGetValue(key, out var entry) || entry.ExpiresAt <= now)
                _entries[key] = entry = new Entry { ExpiresAt = now + window };
            if (entry.Count >= limit) return false;
            entry.Count++;
            return true;
        }
    }

    /// <summary>Xoá bộ đếm (đăng nhập đúng, mã đúng, vừa cấp mã mới).</summary>
    public void Reset(string key)
    {
        lock (_lock) _entries.Remove(key);
    }
}
