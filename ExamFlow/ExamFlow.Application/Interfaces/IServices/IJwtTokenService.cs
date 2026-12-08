using ExamFlow.Application.DTOs.Auth;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IJwtTokenService
{
    (string AccessToken, DateTime ExpiresAt) GenerateAccessToken(long userId, string email, string fullName, string role, int tokenVersion);
    string GenerateRefreshToken();
    string HashToken(string rawToken);
    int RefreshTokenExpireDays { get; }
    string GenerateGoogleOnboardingToken(GoogleTokenPayloadDto profile);
    GoogleTokenPayloadDto ValidateGoogleOnboardingToken(string onboardingToken);
}
