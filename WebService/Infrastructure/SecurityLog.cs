using System.Net;

namespace WebService.Infrastructure;

/// <summary>
/// Ghi các sự kiện bảo mật (OWASP A09): đăng nhập, đổi/đặt lại mật khẩu, bị chặn...
/// KHÔNG bao giờ ghi mật khẩu, token hay mã đặt lại mật khẩu.
/// </summary>
public class SecurityLog
{
    /// <summary>Không ghi nguyên văn tên lạ: người dùng có thể gõ nhầm mật khẩu vào ô tên đăng nhập.</summary>
    public const string UnknownUser = "(không tồn tại)";

    private readonly ILogger _logger;

    public SecurityLog(ILoggerFactory factory) => _logger = factory.CreateLogger("Security");

    public void Info(string eventName, string? username, HttpContext context) =>
        _logger.LogInformation("{Event} user={User} ip={Ip}", eventName, username ?? UnknownUser, ClientIp.Of(context));

    public void Warn(string eventName, string? username, HttpContext context) =>
        _logger.LogWarning("{Event} user={User} ip={Ip}", eventName, username ?? UnknownUser, ClientIp.Of(context));
}

public static class ClientIp
{
    /// <summary>
    /// Qua Cloudflare Tunnel, mọi kết nối đều đến từ cloudflared trên chính máy này (loopback),
    /// IP thật nằm trong header CF-Connecting-IP. Chỉ tin header đó khi kết nối là loopback,
    /// vì máy khác trong LAN có thể tự đặt header giả.
    /// </summary>
    public static string Of(HttpContext context)
    {
        var remote = context.Connection.RemoteIpAddress;
        if (remote == null) return "unknown";
        if (IPAddress.IsLoopback(remote) &&
            IPAddress.TryParse(context.Request.Headers["CF-Connecting-IP"].ToString(), out var real))
            return real.ToString();
        return remote.IsIPv4MappedToIPv6 ? remote.MapToIPv4().ToString() : remote.ToString();
    }
}
