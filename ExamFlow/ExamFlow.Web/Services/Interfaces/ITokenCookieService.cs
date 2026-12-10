namespace ExamFlow.Web.Services.Interfaces;

public interface ITokenCookieService
{
    void SaveTokens(string accessToken, string refreshToken, DateTime? accessTokenExpiresAt = null);
    string? GetAccessToken();
    string? GetRefreshToken();
    void ClearTokens();
}
