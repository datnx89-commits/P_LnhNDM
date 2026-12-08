using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Application.Exceptions;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ExamFlow.Infrastructure.Implement.Services;

public class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public int RefreshTokenExpireDays
    {
        get
        {
            var raw = _configuration["Jwt:RefreshTokenExpireDays"];
            return int.TryParse(raw, out var days) && days > 0 ? days : 7;
        }
    }

    public (string AccessToken, DateTime ExpiresAt) GenerateAccessToken(
        long userId,
        string email,
        string fullName,
        string role,
        int tokenVersion)
    {
        var jwtSection = _configuration.GetSection("Jwt");
        var key = jwtSection["Key"] ?? throw new InvalidOperationException("Jwt:Key is not configured.");
        var issuer = jwtSection["Issuer"];
        var audience = jwtSection["Audience"];
        var expireMinutes = int.TryParse(jwtSection["ExpireMinutes"], out var mins) && mins > 0 ? mins : 60;

        var expiresAt = DateTime.UtcNow.AddMinutes(expireMinutes);
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Name, fullName),
            new(ClaimTypes.Role, role),
            new("role", role),
            new("token_version", tokenVersion.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    public string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public string HashToken(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public string GenerateGoogleOnboardingToken(GoogleTokenPayloadDto profile)
    {
        var jwtSection = _configuration.GetSection("Jwt");
        var key = jwtSection["Key"] ?? throw new InvalidOperationException("Jwt:Key is not configured.");
        var issuer = jwtSection["Issuer"];
        var audience = $"{jwtSection["Audience"]}:onboarding";

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var now = DateTime.UtcNow;

        var claims = new List<Claim>
        {
            new("token_purpose", "GOOGLE_ONBOARDING"),
            new("provider_user_id", profile.ProviderUserId),
            new("email", profile.Email),
            new("name", profile.FullName),
            new("avatar_url", profile.AvatarUrl ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: now,
            expires: now.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public GoogleTokenPayloadDto ValidateGoogleOnboardingToken(string onboardingToken)
    {
        if (string.IsNullOrWhiteSpace(onboardingToken))
            throw new BadRequestException("Phiên chọn vai trò không hợp lệ hoặc đã hết hạn.");

        var jwtSection = _configuration.GetSection("Jwt");
        var key = jwtSection["Key"] ?? throw new InvalidOperationException("Jwt:Key is not configured.");
        var issuer = jwtSection["Issuer"];
        var audience = $"{jwtSection["Audience"]}:onboarding";

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        try
        {
            var principal = handler.ValidateToken(onboardingToken, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                ClockSkew = TimeSpan.FromSeconds(30)
            }, out _);

            var purpose = principal.FindFirst("token_purpose")?.Value;
            var providerUserId = principal.FindFirst("provider_user_id")?.Value;
            var email = principal.FindFirst("email")?.Value?.Trim().ToLowerInvariant();
            var fullName = principal.FindFirst("name")?.Value?.Trim();
            var avatarUrl = principal.FindFirst("avatar_url")?.Value?.Trim();

            if (!string.Equals(purpose, "GOOGLE_ONBOARDING", StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(providerUserId) ||
                string.IsNullOrWhiteSpace(email))
            {
                throw new BadRequestException("Phiên chọn vai trò không hợp lệ hoặc đã hết hạn.");
            }

            return new GoogleTokenPayloadDto
            {
                ProviderUserId = providerUserId,
                Email = email,
                EmailVerified = true,
                FullName = string.IsNullOrWhiteSpace(fullName) ? email.Split('@')[0] : fullName,
                AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl
            };
        }
        catch (BadRequestException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new BadRequestException("Phiên chọn vai trò không hợp lệ hoặc đã hết hạn.");
        }
    }
}
