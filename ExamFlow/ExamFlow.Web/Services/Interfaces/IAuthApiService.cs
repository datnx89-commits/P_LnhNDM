using ExamFlow.Web.Models.Requests.Auth;
using ExamFlow.Web.Models.Responses.Auth;
using ExamFlow.Web.Models.Responses.Common;

namespace ExamFlow.Web.Services.Interfaces;

public interface IAuthApiService
{
    Task<RegisterResponseDto?> RegisterAsync(RegisterRequest request);
    Task<AuthResponseDto?> VerifyEmailAsync(VerifyEmailRequest request);
    Task<MessageResponseDto?> ResendVerificationAsync(ResendVerificationRequest request);
    Task<AuthResponseDto?> LoginAsync(LoginRequest request);
    Task<AuthResponseDto?> GoogleLoginAsync(GoogleLoginRequest request);
    Task<AuthResponseDto?> SelectRoleAsync(SelectRoleRequest request);
    Task<AuthResponseDto?> RefreshTokenAsync(RefreshTokenRequest request);
    Task LogoutAsync();
    Task<MessageResponseDto?> ForgotPasswordAsync(ForgotPasswordRequest request);
    Task<MessageResponseDto?> ResetPasswordAsync(ResetPasswordRequest request);
}
