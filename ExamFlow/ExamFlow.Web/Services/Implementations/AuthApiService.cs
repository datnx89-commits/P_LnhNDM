using System.Net.Http.Headers;
using System.Net.Http.Json;
using ExamFlow.Web.Helpers;
using ExamFlow.Web.Models.Requests.Auth;
using ExamFlow.Web.Models.Responses.Auth;
using ExamFlow.Web.Models.Responses.Common;
using ExamFlow.Web.Services.Interfaces;

namespace ExamFlow.Web.Services.Implementations;

/// <summary>
/// Service riêng cho Xác thực (Login, Register, Verify Email, Refresh Token, Logout, Quên mật khẩu).
/// Dùng HttpClient riêng, hoàn toàn độc lập với ApiClientService của các nghiệp vụ khác.
/// </summary>
public class AuthApiService : IAuthApiService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenCookieService _tokenCookie;
    private readonly ILogger<AuthApiService> _logger;

    public AuthApiService(HttpClient httpClient, ITokenCookieService tokenCookie, ILogger<AuthApiService> logger)
    {
        _httpClient = httpClient;
        _tokenCookie = tokenCookie;
        _logger = logger;
    }

    public async Task<RegisterResponseDto?> RegisterAsync(RegisterRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/auth/register", request);
        return await ApiResponseHelper.ReadOrThrowAsync<RegisterResponseDto>(response);
    }

    public async Task<AuthResponseDto?> VerifyEmailAsync(VerifyEmailRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/auth/verify-email", request);
        return await ApiResponseHelper.ReadOrThrowAsync<AuthResponseDto>(response);
    }

    public async Task<MessageResponseDto?> ResendVerificationAsync(ResendVerificationRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/auth/resend-verification", request);
        return await ApiResponseHelper.ReadOrThrowAsync<MessageResponseDto>(response);
    }

    public async Task<AuthResponseDto?> LoginAsync(LoginRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/auth/login", request);
        _logger.LogInformation("[FE -> API] POST {Uri} => {StatusCode}", response.RequestMessage?.RequestUri, (int)response.StatusCode);
        return await ApiResponseHelper.ReadOrThrowAsync<AuthResponseDto>(response);
    }

    public async Task<AuthResponseDto?> GoogleLoginAsync(GoogleLoginRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/auth/google", request);
        return await ApiResponseHelper.ReadOrThrowAsync<AuthResponseDto>(response);
    }

    public async Task<AuthResponseDto?> SelectRoleAsync(SelectRoleRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/auth/select-role", request);
        return await ApiResponseHelper.ReadOrThrowAsync<AuthResponseDto>(response);
    }

    public async Task<AuthResponseDto?> RefreshTokenAsync(RefreshTokenRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/auth/refresh", request);
        return await ApiResponseHelper.ReadOrThrowAsync<AuthResponseDto>(response);
    }

    public async Task LogoutAsync()
    {
        var accessToken = _tokenCookie.GetAccessToken();
        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        var response = await _httpClient.PostAsJsonAsync("/api/auth/logout", new { });
        await ApiResponseHelper.EnsureSuccessOrThrowAsync(response);
    }

    public async Task<MessageResponseDto?> ForgotPasswordAsync(ForgotPasswordRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/auth/forgot-password", request);
        return await ApiResponseHelper.ReadOrThrowAsync<MessageResponseDto>(response);
    }

    public async Task<MessageResponseDto?> ResetPasswordAsync(ResetPasswordRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/auth/reset-password", request);
        return await ApiResponseHelper.ReadOrThrowAsync<MessageResponseDto>(response);
    }
}
