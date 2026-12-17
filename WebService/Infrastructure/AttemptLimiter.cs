namespace WebService.Infrastructure;

/// <summary>
/// Đếm số lần thử theo khoá để chống dò mật khẩu (OWASP A07).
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
    /// Giữ trước một lượt thử: trả về đây là lượt thứ mấy, 0 nếu đã hết lượt. Dùng hết lượt thì
    /// khoá thêm lockTime tính từ lượt cuối. Phải gọi TRƯỚC khi kiểm tra mật khẩu / mã:
    /// nếu kiểm tra xong mới đếm thì gửi hàng loạt yêu cầu cùng lúc sẽ vượt được giới hạn.
    /// </summary>
    public int Acquire(string key, int limit, TimeSpan window, TimeSpan lockTime)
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
            if (entry.Count >= limit) return 0;
            entry.Count++;
            if (entry.Count == limit) entry.ExpiresAt = now + lockTime;
            return entry.Count;
        }
    }

    /// <summary>Xoá bộ đếm (đăng nhập đúng).</summary>
    public void Reset(string key)
    {
        lock (_lock) _entries.Remove(key);
    }
}
