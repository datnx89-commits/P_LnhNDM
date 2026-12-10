using ExamFlow.Application.DTOs.Auth;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

/// <summary>
/// Development-only authentication responses for testing FE and Swagger.
/// Any password is accepted; no user is created or persisted.
/// </summary>
[ApiController]
[Route("api/auth")]
public sealed class MockAuthController : ControllerBase
{
    [HttpPost("register")]
    public IActionResult Register([FromBody] RegisterRequestDto request)
    {
        return StatusCode(StatusCodes.Status201Created, new RegisterResponseDto
        {
            UserId = 1,
            Email = request.Email,
            Role = request.Role,
            Status = "ACTIVE",
            Message = "Đăng ký mẫu thành công."
        });
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequestDto request)
    {
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return StatusCode(StatusCodes.Status400BadRequest, "Vui lòng nhập đầy đủ Email và Mật khẩu.");
        }

        if (email == "nam.le@student.examflow.edu.vn" || email.StartsWith("locked", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Tài khoản của bạn đã bị khóa bởi Quản trị viên.");
        }

        var role = RoleFromEmail(email);
        return Ok(CreateAuthResponse(email, role));
    }

    [HttpPost("verify-email")]
    public IActionResult VerifyEmail([FromBody] VerifyEmailRequestDto request)
    {
        return Ok(CreateAuthResponse(request.Email, RoleFromEmail(request.Email)));
    }

    [HttpPost("resend-verification")]
    public IActionResult ResendVerification([FromBody] ResendVerificationRequestDto request)
    {
        return Ok(new MessageResponseDto { Message = "Đã nhận yêu cầu mẫu." });
    }

    [HttpPost("google")]
    public IActionResult GoogleLogin([FromBody] GoogleLoginRequestDto request)
    {
        return Ok(CreateAuthResponse("student@example.test", "STUDENT"));
    }

    [HttpPost("select-role")]
    public IActionResult SelectRole([FromBody] SelectRoleRequestDto request)
    {
        return Ok(CreateAuthResponse("student@example.test", request.Role.ToUpperInvariant()));
    }

    [HttpPost("refresh")]
    public IActionResult Refresh([FromBody] RefreshTokenRequestDto request)
    {
        return Ok(CreateAuthResponse("student@example.test", "STUDENT"));
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        return NoContent();
    }

    [HttpPost("forgot-password")]
    public IActionResult ForgotPassword([FromBody] ForgotPasswordRequestDto request)
    {
        return Ok(new MessageResponseDto { Message = "Đã nhận yêu cầu mẫu." });
    }

    [HttpPost("reset-password")]
    public IActionResult ResetPassword([FromBody] ResetPasswordRequestDto request)
    {
        return Ok(new MessageResponseDto { Message = "Đã nhận yêu cầu mẫu." });
    }

    private static string RoleFromEmail(string email)
    {
        if (email.Contains("admin", StringComparison.OrdinalIgnoreCase))
            return "ADMIN";
        if (email.StartsWith("lecturer", StringComparison.OrdinalIgnoreCase) || email.StartsWith("tuan.nguyen", StringComparison.OrdinalIgnoreCase))
            return "LECTURER";
        return "STUDENT";
    }

    private static AuthResponseDto CreateAuthResponse(string email, string role)
    {
        return new AuthResponseDto
        {
            AccessToken = "mock-access-token",
            RefreshToken = "mock-refresh-token",
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            RefreshExpiresAt = DateTime.UtcNow.AddDays(7),
            User = new AuthUserDto
            {
                Id = 1,
                Email = email,
                FullName = "Người dùng mẫu",
                Role = role,
                Status = "ACTIVE"
            }
        };
    }
}
