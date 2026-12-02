using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using PersonelImza.Application;
using PersonelImza.Domain;
using PersonelImza.Infrastructure.Security;

namespace PersonelImza.Api;

public static class Policies
{
    public const string Platform = "platform";       // Comodo platform yöneticisi
    public const string CompanyAdmin = "company-admin"; // Şirket sahibi
    public const string CompanyWrite = "company-write"; // Sahip + İK
    public const string CompanyRead = "company-read";   // Sahip + İK + izleyici
    public const string Owners = "owners";             // Sahip + platform (kullanıcı/denetim yönetimi)
}

public class HttpCurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    private ClaimsPrincipal? P => http.HttpContext?.User;
    public Guid? Id => Guid.TryParse(P?.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : null;
    public string? UserName => P?.FindFirstValue(Claims.Name);
    public UserRole? Role => Enum.TryParse<UserRole>(P?.FindFirstValue(Claims.Role), out var r) ? r : null;
    public Guid? CompanyId => Guid.TryParse(P?.FindFirstValue(Claims.Company), out var id) ? id : null;
    public string? Ip => http.HttpContext?.Connection.RemoteIpAddress?.ToString();
    public string? UserAgent => http.HttpContext?.Request.Headers.UserAgent.ToString();
}

public static class SecurityHeaders
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) => app.Use((ctx, next) =>
    {
        var h = ctx.Response.Headers;
        h.XContentTypeOptions = "nosniff";
        h.XFrameOptions = "DENY";
        h["Referrer-Policy"] = "strict-origin-when-cross-origin";
        h["Permissions-Policy"] = "camera=(), geolocation=(), microphone=(), payment=(), usb=(), interest-cohort=()";
        h["Cross-Origin-Opener-Policy"] = "same-origin";
        h["Cross-Origin-Resource-Policy"] = "same-origin";
        h.ContentSecurityPolicy = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; font-src 'self' data:; " +
                                  "img-src 'self' data: blob:; connect-src 'self'; worker-src 'self' blob:; object-src 'none'; base-uri 'self'; " +
                                  "form-action 'self'; frame-ancestors 'none'" + (ctx.Request.IsHttps ? "; upgrade-insecure-requests" : "");
        if (ctx.Request.Path.StartsWithSegments("/api")) h.CacheControl = "no-store";
        return next(ctx);
    });
}

public static class RefreshCookie
{
    public const string Name = "pi_rt";
    public const string Path = "/api/auth";
    public const string CsrfHeader = "X-Requested-With";
    public const string CsrfValue = "personelimza";

    public static void Set(HttpContext http, string token, DateTime expires) =>
        http.Response.Cookies.Append(Name, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = http.Request.IsHttps || !IsLocal(http),
            SameSite = SameSiteMode.Strict,
            Path = Path,
            Expires = expires,
            IsEssential = true,
        });

    public static void Clear(HttpContext http) =>
        http.Response.Cookies.Delete(Name, new CookieOptions { Path = Path, HttpOnly = true, Secure = http.Request.IsHttps, SameSite = SameSiteMode.Strict });

    private static bool IsLocal(HttpContext http) => http.Request.Host.Host is "localhost" or "127.0.0.1";

    /// <summary>Çerezle gelen isteklerde CSRF koruması: başka siteler bu başlığı ön kontrol (CORS) olmadan gönderemez.</summary>
    public static void RequireCsrfHeader(HttpContext http)
    {
        if (http.Request.Headers[CsrfHeader] != CsrfValue) throw new ForbiddenException("Geçersiz istek kaynağı.");
    }
}
