using System.Text.Json;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.Extensions.Configuration;

namespace ExamFlow.Infrastructure.Implement.Services;

// Xác thực Google ID Token trực tiếp qua endpoint tokeninfo của Google bằng HttpClient có sẵn.
public class GoogleTokenValidator : IGoogleTokenValidator
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public GoogleTokenValidator(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<GoogleUserInfoDto> ValidateIdTokenAsync(string idToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idToken))
        {
            throw new AppException(400, "Thiếu Google ID Token.");
        }

        string? expectedClientId = _configuration["GoogleAuth:ClientId"];
        string url = $"https://oauth2.googleapis.com/tokeninfo?id_token={Uri.EscapeDataString(idToken)}";

        using HttpResponseMessage response = await _httpClient.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new AppException(401, "Google ID Token không hợp lệ hoặc đã hết hạn.");
        }

        string json = await response.Content.ReadAsStringAsync(cancellationToken);
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        string? aud = root.TryGetProperty("aud", out JsonElement audEl) ? audEl.GetString() : null;
        string? sub = root.TryGetProperty("sub", out JsonElement subEl) ? subEl.GetString() : null;
        string? email = root.TryGetProperty("email", out JsonElement emailEl) ? emailEl.GetString() : null;
        string? name = root.TryGetProperty("name", out JsonElement nameEl) ? nameEl.GetString() : null;
        string? picture = root.TryGetProperty("picture", out JsonElement picEl) ? picEl.GetString() : null;

        // Google tokeninfo có thể trả email_verified dạng boolean (true) hoặc chuỗi ("true").
        bool isEmailVerified = root.TryGetProperty("email_verified", out JsonElement verEl)
            && (verEl.ValueKind == JsonValueKind.True
                || (verEl.ValueKind == JsonValueKind.String && string.Equals(verEl.GetString(), "true", StringComparison.OrdinalIgnoreCase)));

        if (!string.IsNullOrWhiteSpace(expectedClientId) && aud != expectedClientId)
        {
            throw new AppException(401, "Google ID Token không khớp ứng dụng ExamFlow.");
        }

        if (string.IsNullOrWhiteSpace(sub) || string.IsNullOrWhiteSpace(email) || !isEmailVerified)
        {
            throw new AppException(401, "Tài khoản Google chưa xác thực email hợp lệ.");
        }

        return new GoogleUserInfoDto
        {
            ProviderUserId = sub,
            Email = email.Trim().ToLowerInvariant(),
            FullName = string.IsNullOrWhiteSpace(name) ? email.Split('@')[0] : name.Trim(),
            AvatarUrl = picture
        };
    }
}
