using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IServices;

public interface ITokenService
{
    string CreateAccessToken(User user);

    string CreateRefreshToken();

    string CreateOnboardingToken(GoogleUserInfoDto googleUser);

    OnboardingTokenPayloadDto? ValidateOnboardingToken(string onboardingToken);

    string HashValue(string rawValue);

    string GenerateSixDigitOtp();

    int GetRefreshTokenExpireDays();
}
