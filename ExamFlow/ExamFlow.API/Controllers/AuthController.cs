using System.Security.Claims;
using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private const string RefreshCookieName = "examflow_refresh_token";

    private readonly IAuthService _authService;
    private readonly ITokenService _tokenService;

    public AuthController(IAuthService authService, ITokenService tokenService)
    {
        _authService = authService;
        _tokenService = tokenService;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<MessageResponseDto>> Register([FromBody] RegisterRequestDto request, CancellationToken cancellationToken)
    {
        MessageResponseDto result = await _authService.RegisterAsync(request, cancellationToken);
        return StatusCode(201, result);
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> VerifyEmail([FromBody] VerifyEmailRequestDto request, CancellationToken cancellationToken)
    {
        AuthResponseDto result = await _authService.VerifyEmailAsync(request, cancellationToken);
        SetRefreshTokenCookie(result.RefreshToken);
        result.RefreshToken = string.Empty;
        return Ok(result);
    }

    [HttpPost("resend-verification")]
    [AllowAnonymous]
    public async Task<ActionResult<MessageResponseDto>> ResendVerification([FromBody] ResendVerificationRequestDto request, CancellationToken cancellationToken)
    {
        MessageResponseDto result = await _authService.ResendVerificationAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginRequestDto request, CancellationToken cancellationToken)
    {
        AuthResponseDto result = await _authService.LoginAsync(request, cancellationToken);
        SetRefreshTokenCookie(result.RefreshToken);
        result.RefreshToken = string.Empty;
        return Ok(result);
    }

    [HttpPost("google")]
    [AllowAnonymous]
    public async Task<ActionResult<GoogleLoginResponseDto>> GoogleLogin([FromBody] GoogleLoginRequestDto request, CancellationToken cancellationToken)
    {
        GoogleLoginResponseDto result = await _authService.GoogleLoginAsync(request, cancellationToken);
        if (!string.IsNullOrEmpty(result.RefreshToken))
        {
            SetRefreshTokenCookie(result.RefreshToken);
            result.RefreshToken = null;
        }
        return Ok(result);
    }

    [HttpPost("google/complete-role")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> CompleteGoogleRole([FromBody] CompleteGoogleRoleRequestDto request, CancellationToken cancellationToken)
    {
        AuthResponseDto result = await _authService.CompleteGoogleRoleAsync(request, cancellationToken);
        SetRefreshTokenCookie(result.RefreshToken);
        result.RefreshToken = string.Empty;
        return Ok(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Refresh([FromBody] RefreshTokenRequestDto? request, CancellationToken cancellationToken)
    {
        string refreshToken = Request.Cookies[RefreshCookieName] ?? request?.RefreshToken ?? string.Empty;
        AuthResponseDto result = await _authService.RefreshAsync(new RefreshTokenRequestDto { RefreshToken = refreshToken }, cancellationToken);
        SetRefreshTokenCookie(result.RefreshToken);
        result.RefreshToken = string.Empty;
        return Ok(result);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] LogoutRequestDto? request, CancellationToken cancellationToken)
    {
        long userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        string refreshToken = Request.Cookies[RefreshCookieName] ?? request?.RefreshToken ?? string.Empty;
        await _authService.LogoutAsync(userId, new LogoutRequestDto { RefreshToken = refreshToken }, cancellationToken);
        ClearRefreshTokenCookie();
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<ActionResult<MessageResponseDto>> ForgotPassword([FromBody] ForgotPasswordRequestDto request, CancellationToken cancellationToken)
    {
        MessageResponseDto result = await _authService.ForgotPasswordAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<ActionResult<MessageResponseDto>> ResetPassword([FromBody] ResetPasswordRequestDto request, CancellationToken cancellationToken)
    {
        MessageResponseDto result = await _authService.ResetPasswordAsync(request, cancellationToken);
        return Ok(result);
    }

    // Lưu refreshToken ở HttpOnly Cookie để JavaScript không thể đọc trộm (chống XSS).
    private void SetRefreshTokenCookie(string refreshToken)
    {
        Response.Cookies.Append(RefreshCookieName, refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/api/auth",
            Expires = DateTimeOffset.UtcNow.AddDays(_tokenService.GetRefreshTokenExpireDays())
        });
    }

    private void ClearRefreshTokenCookie()
    {
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/api/auth"
        });
    }
}
