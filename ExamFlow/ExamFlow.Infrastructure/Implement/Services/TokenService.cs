using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ExamFlow.Infrastructure.Implement.Services;

public class TokenService : ITokenService
{
    private readonly IConfiguration _configuration;

    public TokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string CreateAccessToken(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role),
            new("token_version", user.TokenVersion.ToString()),
            new("token_type", "access")
        };

        int expireMinutes = int.TryParse(_configuration["Jwt:ExpireMinutes"], out int m) ? m : 60;
        return WriteJwtToken(claims, TimeSpan.FromMinutes(expireMinutes));
    }

    public string CreateRefreshToken()
    {
        byte[] randomBytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(randomBytes);
    }

    public string CreateOnboardingToken(GoogleUserInfoDto googleUser)
    {
        var claims = new List<Claim>
        {
            new("token_type", "google_onboarding"),
            new("google_uid", googleUser.ProviderUserId),
            new(ClaimTypes.Email, googleUser.Email),
            new(ClaimTypes.Name, googleUser.FullName),
            new("avatar_url", googleUser.AvatarUrl ?? string.Empty)
        };

        return WriteJwtToken(claims, TimeSpan.FromMinutes(15));
    }

    public OnboardingTokenPayloadDto? ValidateOnboardingToken(string onboardingToken)
    {
        if (string.IsNullOrWhiteSpace(onboardingToken))
        {
            return null;
        }

        var handler = new JwtSecurityTokenHandler();
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = _configuration["Jwt:Issuer"],
            ValidAudience = _configuration["Jwt:Audience"],
            IssuerSigningKey = GetSigningKey(),
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        try
        {
            ClaimsPrincipal principal = handler.ValidateToken(onboardingToken, parameters, out _);
            if (principal.FindFirst("token_type")?.Value != "google_onboarding")
            {
                return null;
            }

            string? googleUid = principal.FindFirst("google_uid")?.Value;
            string? email = principal.FindFirst(ClaimTypes.Email)?.Value;
            string? fullName = principal.FindFirst(ClaimTypes.Name)?.Value;
            string? avatarUrl = principal.FindFirst("avatar_url")?.Value;

            if (string.IsNullOrWhiteSpace(googleUid) || string.IsNullOrWhiteSpace(email))
            {
                return null;
            }

            return new OnboardingTokenPayloadDto
            {
                ProviderUserId = googleUid,
                Email = email,
                FullName = string.IsNullOrWhiteSpace(fullName) ? email.Split('@')[0] : fullName,
                AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl
            };
        }
        catch
        {
            return null;
        }
    }

    public string HashValue(string rawValue)
    {
        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawValue));
        return Convert.ToHexString(hashBytes);
    }

    public string GenerateSixDigitOtp()
    {
        int code = RandomNumberGenerator.GetInt32(100_000, 1_000_000);
        return code.ToString();
    }

    public int GetRefreshTokenExpireDays()
    {
        return int.TryParse(_configuration["Jwt:RefreshTokenExpireDays"], out int days) ? days : 7;
    }

    private string WriteJwtToken(List<Claim> claims, TimeSpan lifetime)
    {
        var credentials = new SigningCredentials(GetSigningKey(), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.Add(lifetime),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private SymmetricSecurityKey GetSigningKey()
    {
        string key = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Chưa cấu hình Jwt:Key trong appsettings.json.");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
    }
}
