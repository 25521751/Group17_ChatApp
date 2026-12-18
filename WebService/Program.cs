using WebService.Data;
using WebService.Infrastructure;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.Extensions.FileProviders;

// =====================================================================
//  ZaluChat Web API (Nhóm 17)
//  WinForms (ClientForm)  ──HTTP + JSON──▶  WebService  ──ADO.NET──▶  SQL Server
// =====================================================================

Console.OutputEncoding = new UTF8Encoding(false);

var builder = WebApplication.CreateBuilder(args);

// Tự kiểm tra dữ liệu trong controller để trả mã lỗi giống AccountService (INVALID_USERNAME...)
builder.Services.AddControllers(options =>
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);
builder.Services.AddSingleton<Db>();
builder.Services.AddSingleton<EmailSender>();
builder.Services.AddSingleton<SecurityLog>();
builder.Services.AddSingleton<AttemptLimiter>();

// Mỗi IP tối đa 30 yêu cầu/phút tới /api/auth/... (giới hạn theo tài khoản nằm trong AuthController)
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        context.Request.Path.StartsWithSegments("/api/auth")
            ? RateLimitPartition.GetFixedWindowLimiter(ClientIp.Of(context),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) })
            : RateLimitPartition.GetNoLimiter(""));
    options.OnRejected = async (rejected, cancel) =>
    {
        var context = rejected.HttpContext;
        context.RequestServices.GetRequiredService<SecurityLog>().Warn("RATE_LIMITED", "-", context);
        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.Response.WriteAsJsonAsync(
            new { code = "RATE_LIMITED", message = "Bạn thao tác quá nhanh, hãy thử lại sau một phút." }, cancel);
    };
});

var app = builder.Build();

// Thư mục lưu ảnh đại diện và tệp gửi trong chat: wwwroot/uploads
var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
Directory.CreateDirectory(Path.Combine(webRoot, "uploads"));

// Kiểm tra kết nối SQL Server và tạo tài khoản mẫu
try
{
    DemoData.Seed(app.Services.GetRequiredService<Db>(), app.Configuration, app.Environment, app.Logger);
}
catch (Exception ex)
{
    app.Logger.LogError("Không kết nối được SQL Server: {Message}", ex.Message);
    app.Logger.LogError("Kiểm tra: đã chạy Database/ZaluChat.sql chưa, và chuỗi ConnectionStrings:ZaluChat trong appsettings.json.");
    return;
}

app.Use(async (context, next) =>
{
    var stopwatch = System.Diagnostics.Stopwatch.StartNew();
    try
    {
        await next();
    }
    finally
    {
        stopwatch.Stop();
        app.Logger.LogInformation(
            "HTTP {Method} {Path} returned {StatusCode} in {ElapsedMs} ms from {RemoteIp}",
            context.Request.Method,
            context.Request.Path.Value,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds,
            ClientIp.Of(context));
    }
});
app.UseMiddleware<ErrorMiddleware>();   // đổi lỗi thành JSON {code, message}
app.UseRateLimiter();                   // chống gửi dồn dập vào /api/auth/...
app.UseMiddleware<TokenMiddleware>();   // kiểm tra "Authorization: Bearer <token>" cho /api và /uploads
app.UseMiddleware<UploadAccessMiddleware>();   // tệp chat: chỉ thành viên phòng mới tải được
// Phục vụ /uploads/... (ảnh, tệp) sau khi đã kiểm tra quyền; đường dẫn viết kiểu khác thì không phục vụ.
// Chỉ rõ FileProvider vì lần chạy đầu chưa có wwwroot, ASP.NET sẽ không tự phục vụ thư mục vừa tạo.
app.UseWhen(context => UploadPath.IsUpload(context.Request.Path.Value ?? ""), branch =>
    branch.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(webRoot),
        // Mặc định ASP.NET trả 404 với đuôi nó không biết (.7z, .mkv)
        ServeUnknownFileTypes = true,
        DefaultContentType = "application/octet-stream",
        // Trình duyệt phải theo đúng Content-Type, không tự đoán một tệp .txt là trang web rồi chạy script trong đó
        OnPrepareResponse = file => file.Context.Response.Headers.XContentTypeOptions = "nosniff"
    }));
app.MapControllers();
app.MapGet("/", () => "ZaluChat Web API đang chạy. Thử bằng Postman: POST /api/auth/login");

app.Run();
