using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebService.Data;
using WebService.Infrastructure;
using WebService.Models;

namespace WebService.Controllers;

/// <summary>Nhóm chức năng 1 - Quản lý tài khoản: đăng ký, đăng nhập, đăng xuất, mật khẩu, phiên đăng nhập.</summary>
[Route("api/auth")]
public class AuthController : ApiControllerBase
{
    private readonly EmailSender _email;
    private readonly IConfiguration _config;
    private readonly SecurityLog _security;
    private readonly AttemptLimiter _limiter;

    public AuthController(Db db, EmailSender email, IConfiguration config, SecurityLog security, AttemptLimiter limiter) : base(db)
    {
        _limiter = limiter;
        _security = security;
        _email = email;
        _config = config;
    }

    // Nhập sai mã OTP quá MaxResetAttempts lần: huỷ mã và khoá chức năng quên mật khẩu ResetLockMinutes phút
    private const int MaxResetAttempts = 5;
    private const int ResetLockMinutes = 10;

    // Nhập sai mật khẩu 5 lần trong 15 phút: khoá đăng nhập tài khoản đó 15 phút
    private const int MaxLoginAttempts = 5;
    private static readonly TimeSpan LoginWindow = TimeSpan.FromMinutes(15);

    private record Account(string Username, string DisplayName, string Email, byte[] Salt, byte[] Hash);

    private Account? FindAccount(string where, object args) => Db.QueryFirst(
        "SELECT Username, DisplayName, Email, PasswordSalt, PasswordHash FROM Users WHERE " + where, args,
        r => new Account(r.Str("Username"), r.Str("DisplayName"), r.Str("Email"), (byte[])r["PasswordSalt"], (byte[])r["PasswordHash"]));

    /// <summary>POST /api/auth/register - tạo tài khoản, tự vào phòng GLOBAL.</summary>
    [HttpPost("register")]
    public ActionResult<ResultDto> Register(RegisterRequest req)
    {
        var username = Rules.Username(req.Username);
        var email = Rules.Email(req.Email);
        var password = Rules.Password(req.Password);
        var displayName = Rules.DisplayName(string.IsNullOrWhiteSpace(req.DisplayName) ? username : req.DisplayName);

        if (UserExists(username)) throw ApiError.Conflict("USERNAME_EXISTS", "Tên đăng nhập đã tồn tại.");
        if (Db.Exists("SELECT COUNT(*) FROM Users WHERE Email = @email", new { email }))
            throw ApiError.Conflict("EMAIL_EXISTS", "Email đã được sử dụng.");

        var (salt, hash) = PasswordHasher.Hash(password);
        try
        {
            Db.Execute(
                "INSERT INTO Users (Username, Email, DisplayName, PasswordSalt, PasswordHash) VALUES (@username, @email, @displayName, @salt, @hash)",
                new { username, email, displayName, salt, hash });
        }
        catch (SqlException ex) when (Db.IsDuplicateKey(ex))
        {
            throw ApiError.Conflict("USERNAME_EXISTS", "Tên đăng nhập hoặc email đã tồn tại.");
        }
        Db.Execute("INSERT INTO RoomMembers (RoomId, Username) VALUES ('GLOBAL', @username)", new { username });

        _security.Info("REGISTERED", username, HttpContext);
        return new ResultDto("REGISTERED", "Đăng ký thành công.");
    }

    /// <summary>POST /api/auth/login - trả về token để gửi kèm các yêu cầu sau.</summary>
    [HttpPost("login")]
    public ActionResult<LoginResponse> Login(LoginRequest req)
    {
        var account = FindAccount("Username = @username", new { username = (req.Username ?? "").Trim() });
        // Dùng Username trong database làm khoá: SQL Server coi "alice" và "ALICE" là một
        var loginKey = "login:" + (account?.Username ?? req.Username ?? "").Trim().ToLowerInvariant();
        if (_limiter.Acquire(loginKey, MaxLoginAttempts, LoginWindow, LoginWindow) == 0)
        {
            _security.Warn("LOGIN_LOCKED", account?.Username, HttpContext);
            throw ApiError.TooMany("TOO_MANY_ATTEMPTS", "Đăng nhập sai quá nhiều lần, hãy thử lại sau 15 phút.");
        }
        if (account == null) PasswordHasher.VerifyNothing(req.Password ?? "");   // tốn thời gian như tài khoản thật, không lộ tên nào tồn tại
        var needsRehash = false;
        if (account == null || !PasswordHasher.Verify(req.Password ?? "", account.Salt, account.Hash, out needsRehash))
        {
            _security.Warn("LOGIN_FAILED", account?.Username, HttpContext);
            throw ApiError.Unauthorized("INVALID_CREDENTIALS", "Sai tên đăng nhập hoặc mật khẩu.");
        }

        _limiter.Reset(loginKey);
        if (needsRehash)
        {
            // Chỉ lúc này mới có mật khẩu gốc để băm lại. Điều kiện @oldHash: không ghi đè nếu mật khẩu vừa được đổi ở nơi khác
            var (salt, hash) = PasswordHasher.Hash(req.Password!);
            Db.Execute("UPDATE Users SET PasswordSalt = @salt, PasswordHash = @hash WHERE Username = @username AND PasswordHash = @oldHash",
                new { salt, hash, username = account.Username, oldHash = account.Hash });
            _security.Info("PASSWORD_REHASHED", account.Username, HttpContext);
        }

        var token = SecretHasher.NewToken();
        var days = _config.GetValue("SessionDays", 7);
        var device = string.IsNullOrWhiteSpace(req.Device) ? "ClientForm" : req.Device.Trim();
        if (device.Length > 100) device = device[..100];

        Db.Execute(
            "INSERT INTO Sessions (Token, Username, Device, ExpiresAt) VALUES (@token, @username, @device, DATEADD(DAY, @days, SYSDATETIME()))",
            new { token = SecretHasher.HashToken(token), username = account.Username, device, days });
        Db.Execute("UPDATE Users SET LastSeen = SYSDATETIME() WHERE Username = @username", new { username = account.Username });

        // Giống server TCP: đăng nhập là có mặt trong phòng GLOBAL
        if (!Db.Exists("SELECT COUNT(*) FROM RoomMembers WHERE RoomId = 'GLOBAL' AND Username = @username", new { username = account.Username }))
            Db.Execute("INSERT INTO RoomMembers (RoomId, Username) VALUES ('GLOBAL', @username)", new { username = account.Username });

        _security.Info("LOGIN_OK", account.Username, HttpContext);
        return new LoginResponse(token, account.Username, account.DisplayName, account.Email, DateTime.Now.AddDays(days));
    }

    /// <summary>POST /api/auth/logout - xoá phiên hiện tại (thiết bị khác vẫn đăng nhập).</summary>
    [HttpPost("logout")]
    public ActionResult<ResultDto> Logout()
    {
        Db.Execute("DELETE FROM Sessions WHERE Token = @token", new { token = CurrentToken });
        return new ResultDto("LOGGED_OUT", "Đã đăng xuất.");
    }

    /// <summary>PUT /api/auth/password - đổi mật khẩu; các thiết bị khác bị đăng xuất.</summary>
    [HttpPut("password")]
    public ActionResult<ResultDto> ChangePassword(ChangePasswordRequest req)
    {
        var account = FindAccount("Username = @me", new { me = Me })!;
        if (!PasswordHasher.Verify(req.OldPassword ?? "", account.Salt, account.Hash))
        {
            _security.Warn("PASSWORD_CHANGE_FAILED", Me, HttpContext);
            throw ApiError.BadRequest("WRONG_PASSWORD", "Mật khẩu cũ không đúng.");
        }

        var (salt, hash) = PasswordHasher.Hash(Rules.Password(req.NewPassword));
        Db.Execute("UPDATE Users SET PasswordSalt = @salt, PasswordHash = @hash WHERE Username = @me", new { salt, hash, me = Me });
        Db.Execute("DELETE FROM Sessions WHERE Username = @me AND Token <> @token", new { me = Me, token = CurrentToken });
        _security.Info("PASSWORD_CHANGED", Me, HttpContext);
        return new ResultDto("PASSWORD_CHANGED", "Đã đổi mật khẩu.");
    }

    /// <summary>POST /api/auth/forgot-password - gửi mã 6 số qua email (hiệu lực 10 phút).</summary>
    [HttpPost("forgot-password")]
    public ActionResult<ResultDto> ForgotPassword(ForgotPasswordRequest req)
    {
        var email = (req.Email ?? "").Trim();
        var account = FindAccount("Email = @email", new { email });

        // Giới hạn số lần xin mã: 3 lần/15 phút và 10 lần/ngày cho mỗi email
        var emailKey = (account?.Email ?? email).ToLowerInvariant();
        var quarter = TimeSpan.FromMinutes(15);
        var day = TimeSpan.FromDays(1);
        if (_limiter.Acquire("forgot:" + emailKey, 3, quarter, quarter) == 0 ||
            _limiter.Acquire("forgot-day:" + emailKey, 10, day, day) == 0)
        {
            _security.Warn("RESET_REQUEST_LIMITED", account?.Username, HttpContext);
            throw ApiError.TooMany("TOO_MANY_REQUESTS", "Bạn đã yêu cầu mã quá nhiều lần, hãy thử lại sau.");
        }

        // Đang bị khoá vì nhập sai nhiều lần thì không cấp mã mới (nếu không, kẻ đoán mã chỉ cần xin mã khác để đoán tiếp)
        if (account != null && !IsResetLocked(account.Username))
        {
            var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            // KHÔNG đưa ResetAttempts về 0: nếu không, cứ sai 4 lần lại xin mã mới thì không bao giờ bị khoá
            Db.Execute("UPDATE Users SET ResetCode = @code, ResetCodeExpires = DATEADD(MINUTE, 10, SYSDATETIME()) WHERE Username = @username",
                new { code = SecretHasher.HashResetCode(account.Username, code), username = account.Username });
            _email.SendInBackground(account.Email, "Mã đặt lại mật khẩu Zalu",
                $"Xin chào {account.DisplayName},\n\nMã đặt lại mật khẩu của bạn là: {code}\nMã có hiệu lực trong 10 phút.");
        }
        _security.Info("RESET_REQUESTED", account?.Username, HttpContext);
        // Trả cùng một câu dù email có tồn tại hay không, để không lộ email nào đã đăng ký
        return new ResultDto("CODE_SENT", "Nếu email đã đăng ký, mã xác nhận đã được gửi.");
    }

    /// <summary>POST /api/auth/reset-password - đặt mật khẩu mới bằng mã trong email.</summary>
    [HttpPost("reset-password")]
    public ActionResult<ResultDto> ResetPassword(ResetPasswordRequest req)
    {
        var newPassword = Rules.Password(req.NewPassword);   // kiểm tra trước để mật khẩu sai định dạng không bị tính là nhập sai mã
        var username = CheckResetCode(req.Email, req.Code);

        var (salt, hash) = PasswordHasher.Hash(newPassword);
        Db.Execute("UPDATE Users SET PasswordSalt = @salt, PasswordHash = @hash, ResetCode = NULL, ResetCodeExpires = NULL, " +
                   "ResetAttempts = 0, ResetLockedUntil = NULL WHERE Username = @username",
            new { salt, hash, username });
        Db.Execute("DELETE FROM Sessions WHERE Username = @username", new { username });
        _security.Info("PASSWORD_RESET", username, HttpContext);
        return new ResultDto("PASSWORD_RESET", "Đã đặt lại mật khẩu, hãy đăng nhập lại.");
    }
    /// <summary>POST /api/auth/verify-reset-code - chỉ kiểm tra mã OTP đúng và còn hạn.</summary>
    [HttpPost("verify-reset-code")]
    public ActionResult<ResultDto> VerifyResetCode(VerifyCodeRequest req)
    {
        CheckResetCode(req.Email, req.Code);

        // Không xóa mã ở đây vì bước đổi mật khẩu còn cần dùng lại
        return new ResultDto("CODE_VALID", "Mã hợp lệ.");
    }

    private bool IsResetLocked(string username) => Db.Exists(
        "SELECT COUNT(*) FROM Users WHERE Username = @username AND ResetLockedUntil > SYSDATETIME()", new { username });

    /// <summary>
    /// Kiểm tra mã OTP, trả về Username nếu đúng. Sai đủ 5 lần thì huỷ mã và khoá 10 phút
    /// (kể cả nhập đúng trong lúc khoá cũng bị từ chối). Email không tồn tại cũng bị đếm và
    /// trả lời y hệt, để không lộ email nào đã đăng ký.
    /// </summary>
    private string CheckResetCode(string? emailInput, string? codeInput)
    {
        var email = (emailInput ?? "").Trim();
        var code = (codeInput ?? "").Trim();

        var username = Db.Scalar("SELECT Username FROM Users WHERE Email = @email", new { email }) as string;
        if (username == null)
        {
            var attempt = _limiter.Acquire("code:" + email.ToLowerInvariant(), MaxResetAttempts,
                TimeSpan.FromDays(1), TimeSpan.FromMinutes(ResetLockMinutes));
            throw ResetCodeError(null, locked: attempt == 0 || attempt == MaxResetAttempts);
        }

        // Giữ lượt thử TRƯỚC khi so mã, trong một câu UPDATE: gửi nhiều yêu cầu cùng lúc cũng không quá 5 lượt.
        // Lượt thứ 5 đặt luôn ResetLockedUntil (nhập đúng thì gỡ ra bên dưới); hết hạn khoá thì đếm lại từ 1.
        var acquired = Db.Execute(
            "UPDATE Users SET " +
            "  ResetAttempts = CASE WHEN ResetLockedUntil IS NULL THEN ResetAttempts + 1 ELSE 1 END, " +
            "  ResetLockedUntil = CASE WHEN ResetLockedUntil IS NULL AND ResetAttempts + 1 >= @max " +
            "                          THEN DATEADD(MINUTE, @lockMinutes, SYSDATETIME()) ELSE NULL END " +
            "WHERE Username = @username AND (ResetLockedUntil IS NULL OR ResetLockedUntil <= SYSDATETIME())",
            new { username, max = MaxResetAttempts, lockMinutes = ResetLockMinutes });
        if (acquired == 0) throw ResetCodeError(username, locked: true);

        if (Db.Exists("SELECT COUNT(*) FROM Users WHERE Username = @username AND ResetCode = @code AND ResetCodeExpires > SYSDATETIME()",
                new { username, code = SecretHasher.HashResetCode(username, code) }))
        {
            Db.Execute("UPDATE Users SET ResetAttempts = 0, ResetLockedUntil = NULL WHERE Username = @username", new { username });
            return username;
        }

        var locked = IsResetLocked(username);
        if (locked)
            Db.Execute("UPDATE Users SET ResetCode = NULL, ResetCodeExpires = NULL WHERE Username = @username", new { username });
        throw ResetCodeError(username, locked);
    }

    private ApiError ResetCodeError(string? username, bool locked)
    {
        _security.Warn(locked ? "RESET_CODE_LOCKED" : "RESET_CODE_FAILED", username, HttpContext);
        return locked
            ? ApiError.TooMany("TOO_MANY_ATTEMPTS", $"Bạn đã nhập sai mã {MaxResetAttempts} lần. Vui lòng thử lại sau {ResetLockMinutes} phút.")
            : ApiError.BadRequest("INVALID_CODE", "Mã không đúng hoặc đã hết hạn.");
    }

    /// <summary>GET /api/auth/sessions - các thiết bị đang đăng nhập (Cài đặt → Bảo mật).</summary>
    [HttpGet("sessions")]
    public ActionResult<List<SessionDto>> Sessions()
    {
        var current = CurrentToken;
        return Db.Query(
            "SELECT Token, Device, LoginAt, ExpiresAt FROM Sessions WHERE Username = @me AND ExpiresAt > SYSDATETIME() ORDER BY LoginAt DESC",
            new { me = Me },
            r => new SessionDto(r.Str("Token")[..6] + "…", r.StrOrNull("Device"), r.Date("LoginAt"), r.Date("ExpiresAt"), r.Str("Token") == current));
    }

    /// <summary>DELETE /api/auth/sessions/others - đăng xuất mọi thiết bị khác.</summary>
    [HttpDelete("sessions/others")]
    public ActionResult<ResultDto> LogoutOthers()
    {
        var count = Db.Execute("DELETE FROM Sessions WHERE Username = @me AND Token <> @token", new { me = Me, token = CurrentToken });
        _security.Info("OTHER_SESSIONS_REMOVED", Me, HttpContext);
        return new ResultDto("SESSIONS_REMOVED", $"Đã đăng xuất {count} thiết bị khác.");
    }
}
