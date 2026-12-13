using ExamFlow.Application.DTOs.Auth;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IAuthService
{
    Task<MessageResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default);

    Task<AuthResponseDto> VerifyEmailAsync(VerifyEmailRequestDto request, CancellationToken cancellationToken = default);

    Task<MessageResponseDto> ResendVerificationAsync(ResendVerificationRequestDto request, CancellationToken cancellationToken = default);

    Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);

    Task<GoogleLoginResponseDto> GoogleLoginAsync(GoogleLoginRequestDto request, CancellationToken cancellationToken = default);

    Task<AuthResponseDto> CompleteGoogleRoleAsync(CompleteGoogleRoleRequestDto request, CancellationToken cancellationToken = default);

    Task<AuthResponseDto> RefreshAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default);

    Task LogoutAsync(long userId, LogoutRequestDto request, CancellationToken cancellationToken = default);

    Task<MessageResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request, CancellationToken cancellationToken = default);

    Task<MessageResponseDto> ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default);
}
