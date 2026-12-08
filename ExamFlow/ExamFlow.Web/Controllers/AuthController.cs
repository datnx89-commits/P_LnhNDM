using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.Web.Controllers;

public class AuthController : Controller
{
    [HttpGet("/login")]
    public IActionResult Login() => View();

    [HttpGet("/register")]
    public IActionResult Register() => View();

    [HttpGet("/verify-email")]
    public IActionResult VerifyEmail() => View();

    [HttpGet("/onboarding/select-role")]
    public IActionResult SelectRole() => View();

    [HttpGet("/forgot-password")]
    public IActionResult ForgotPassword() => View();

    [HttpGet("/reset-password")]
    public IActionResult ResetPassword() => View();

    [HttpGet("/forbidden")]
    public IActionResult Forbidden() => View();

    [HttpGet("/logout")]
    [HttpPost("/logout")]
    public IActionResult Logout() => RedirectToAction(nameof(Login));
}
