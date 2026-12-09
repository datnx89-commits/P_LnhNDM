using System.IdentityModel.Tokens.Jwt;
using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Application.Exceptions;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace ExamFlow.Infrastructure.Implement.Services;

public class GoogleTokenValidator : IGoogleTokenValidator
{
    private const string GoogleCertsUrl = "https://www.googleapis.com/oauth2/v3/certs";
    private static readonly string[] ValidIssuers = ["https://accounts.google.com", "accounts.google.com"];
    private static readonly SemaphoreSlim JwksLock = new(1, 1);

    private static JsonWebKeySet? _cachedJwks;
    private static DateTime _jwksExpiresAt = DateTime.MinValue;

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GoogleTokenValidator> _logger;

    public GoogleTokenValidator(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<GoogleTokenValidator> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<GoogleTokenPayloadDto> ValidateIdTokenAsync(string idToken, CancellationToken cancellationToken = default)
    {
        var clientId = _configuration["GoogleAuth:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
            throw new InvalidOperationException("GoogleAuth:ClientId is not configured.");

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        if (!handler.CanReadToken(idToken))
            throw new UnauthorizedException("Token Google không hợp lệ hoặc đã hết hạn.");

        var jwks = await GetGoogleJwksAsync(forceRefresh: false, cancellationToken);

        try
        {
            return ValidateWithJwks(handler, idToken, clientId, jwks);
        }
        catch (SecurityTokenInvalidSignatureException)
        {
            // Google may have rotated signing keys; refresh JWKS once before rejecting.
            jwks = await GetGoogleJwksAsync(forceRefresh: true, cancellationToken);
            try
            {
                return ValidateWithJwks(handler, idToken, clientId, jwks);
            }
            catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
            {
                _logger.LogWarning(ex, "Google ID token validation failed after JWKS refresh.");
                throw new UnauthorizedException("Token Google không hợp lệ hoặc đã hết hạn.");
            }
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            _logger.LogWarning(ex, "Google ID token validation failed.");
            throw new UnauthorizedException("Token Google không hợp lệ hoặc đã hết hạn.");
        }
    }

    private static GoogleTokenPayloadDto ValidateWithJwks(
        JwtSecurityTokenHandler handler,
        string idToken,
        string clientId,
        JsonWebKeySet jwks)
    {
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = ValidIssuers,
            ValidateAudience = true,
            ValidAudience = clientId,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = jwks.GetSigningKeys(),
            ClockSkew = TimeSpan.FromMinutes(2)
        };

        var principal = handler.ValidateToken(idToken, parameters, out _);

        var sub = principal.FindFirst("sub")?.Value;
        var email = principal.FindFirst("email")?.Value?.Trim().ToLowerInvariant();
        var emailVerifiedRaw = principal.FindFirst("email_verified")?.Value;
        var emailVerified = string.Equals(emailVerifiedRaw, "true", StringComparison.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(sub) || string.IsNullOrWhiteSpace(email) || !emailVerified)
            throw new UnauthorizedException("Token Google không hợp lệ hoặc đã hết hạn.");

        var fullName = principal.FindFirst("name")?.Value?.Trim();
        if (string.IsNullOrWhiteSpace(fullName))
            fullName = email.Split('@')[0];

        var avatarUrl = principal.FindFirst("picture")?.Value?.Trim();

        return new GoogleTokenPayloadDto
        {
            ProviderUserId = sub,
            Email = email,
            EmailVerified = emailVerified,
            FullName = fullName.Length > 150 ? fullName[..150] : fullName,
            AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) || avatarUrl.Length > 500 ? null : avatarUrl
        };
    }

    private async Task<JsonWebKeySet> GetGoogleJwksAsync(bool forceRefresh, CancellationToken cancellationToken)
    {
        if (!forceRefresh && _cachedJwks is not null && DateTime.UtcNow < _jwksExpiresAt)
            return _cachedJwks;

        await JwksLock.WaitAsync(cancellationToken);
        try
        {
            if (!forceRefresh && _cachedJwks is not null && DateTime.UtcNow < _jwksExpiresAt)
                return _cachedJwks;

            var jwksJson = await _httpClient.GetStringAsync(GoogleCertsUrl, cancellationToken);
            _cachedJwks = new JsonWebKeySet(jwksJson);
            _jwksExpiresAt = DateTime.UtcNow.AddHours(1);
            return _cachedJwks;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch Google OAuth JWKS certificates.");
            if (_cachedJwks is not null)
                return _cachedJwks;

            throw new UnauthorizedException("Token Google không hợp lệ hoặc đã hết hạn.");
        }
        finally
        {
            JwksLock.Release();
        }
    }
}
