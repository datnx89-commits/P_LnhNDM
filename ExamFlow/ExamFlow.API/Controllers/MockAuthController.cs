using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

/// <summary>
/// Sample authentication responses for Swagger and frontend development.
/// No accounts or tokens are persisted.
/// </summary>
[ApiController]
[Route("api/mock/auth")]
public sealed class MockAuthController : ControllerBase
{
    [HttpPost("register")]
    public IActionResult Register([FromBody] JsonElement request)
    {
        var email = ReadString(request, "email");
        var role = ReadString(request, "role");

        return StatusCode(StatusCodes.Status201Created, new
        {
            userId = 1,
            email,
            role = string.IsNullOrWhiteSpace(role) ? "STUDENT" : role.ToUpperInvariant(),
            status = "ACTIVE",
            message = "Đăng ký mẫu thành công."
        });
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] JsonElement request)
    {
        var email = ReadString(request, "email");
        return Ok(CreateAuthResponse(email, RoleFromEmail(email)));
    }

    [HttpPost("verify-email")]
    public IActionResult VerifyEmail([FromBody] JsonElement request)
    {
        var email = ReadString(request, "email");
        return Ok(CreateAuthResponse(email, RoleFromEmail(email)));
    }

    [HttpPost("resend-verification")]
    public IActionResult ResendVerification([FromBody] JsonElement request)
    {
        return Ok(new { message = "Đã nhận yêu cầu mẫu." });
    }

    [HttpPost("google")]
    public IActionResult GoogleLogin([FromBody] JsonElement request)
    {
        return Ok(CreateAuthResponse("student@example.test", "STUDENT"));
    }

    [HttpPost("select-role")]
    public IActionResult SelectRole([FromBody] JsonElement request)
    {
        var role = ReadString(request, "role");
        return Ok(CreateAuthResponse("student@example.test", role.ToUpperInvariant()));
    }

    [HttpPost("refresh")]
    public IActionResult Refresh([FromBody] JsonElement request)
    {
        return Ok(CreateAuthResponse("student@example.test", "STUDENT"));
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        return NoContent();
    }

    [HttpPost("forgot-password")]
    public IActionResult ForgotPassword([FromBody] JsonElement request)
    {
        return Ok(new { message = "Đã nhận yêu cầu mẫu." });
    }

    [HttpPost("reset-password")]
    public IActionResult ResetPassword([FromBody] JsonElement request)
    {
        return Ok(new { message = "Đã nhận yêu cầu mẫu." });
    }

    private static string ReadString(JsonElement request, string property)
    {
        if (request.ValueKind == JsonValueKind.Object &&
            request.TryGetProperty(property, out var value) &&
            value.ValueKind == JsonValueKind.String)
        {
            return value.GetString() ?? string.Empty;
        }

        return string.Empty;
    }

    private static string RoleFromEmail(string email)
    {
        if (email.StartsWith("admin", StringComparison.OrdinalIgnoreCase))
            return "ADMIN";
        if (email.StartsWith("lecturer", StringComparison.OrdinalIgnoreCase))
            return "LECTURER";
        return "STUDENT";
    }

    private static object CreateAuthResponse(string email, string role)
    {
        return new
        {
            accessToken = "mock-access-token",
            refreshToken = "mock-refresh-token",
            expiresAt = DateTime.UtcNow.AddHours(1),
            refreshExpiresAt = DateTime.UtcNow.AddDays(7),
            requiresRoleSelection = false,
            onboardingToken = (string?)null,
            user = new
            {
                id = 1,
                email = string.IsNullOrWhiteSpace(email) ? "student@example.test" : email,
                fullName = "Người dùng mẫu",
                role,
                status = "ACTIVE"
            }
        };
    }
}
