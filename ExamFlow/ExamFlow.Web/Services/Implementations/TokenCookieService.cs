using ExamFlow.Web.Services.Interfaces;

namespace ExamFlow.Web.Services.Implementations;

/// <summary>
/// Quản lý lưu, đọc và xóa JWT AccessToken / RefreshToken trong HttpOnly Cookie.
/// </summary>
public class TokenCookieService : ITokenCookieService
{
    private const string AccessTokenCookieName = "ExamFlow.AccessToken";
    private const string RefreshTokenCookieName = "ExamFlow.RefreshToken";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public TokenCookieService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public void SaveTokens(string accessToken, string refreshToken, DateTime? accessTokenExpiresAt = null)
    {
        var context = _httpContextAccessor.HttpContext;
        if (context == null)
        {
            return;
        }

        // Lưu AccessToken vào HttpOnly Cookie (JS không đọc được -> an toàn hơn localStorage)
        var accessCookieOptions = BuildCookieOptions(context, accessTokenExpiresAt ?? DateTime.UtcNow.AddHours(1));
        context.Response.Cookies.Append(AccessTokenCookieName, accessToken, accessCookieOptions);

        // Lưu RefreshToken vào HttpOnly Cookie với thời hạn dài hơn (7 ngày)
        var refreshCookieOptions = BuildCookieOptions(context, DateTime.UtcNow.AddDays(7));
        context.Response.Cookies.Append(RefreshTokenCookieName, refreshToken, refreshCookieOptions);
    }

    public string? GetAccessToken()
    {
        return _httpContextAccessor.HttpContext?.Request.Cookies[AccessTokenCookieName];
    }

    public string? GetRefreshToken()
    {
        return _httpContextAccessor.HttpContext?.Request.Cookies[RefreshTokenCookieName];
    }

    public void ClearTokens()
    {
        var context = _httpContextAccessor.HttpContext;
        if (context == null)
        {
            return;
        }

        context.Response.Cookies.Delete(AccessTokenCookieName);
        context.Response.Cookies.Delete(RefreshTokenCookieName);
    }

    private static CookieOptions BuildCookieOptions(HttpContext context, DateTime expiresUtc)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = context.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Expires = new DateTimeOffset(DateTime.SpecifyKind(expiresUtc, DateTimeKind.Utc))
        };
    }
}
