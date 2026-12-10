using ExamFlow.Web.Exceptions;
using ExamFlow.Web.Models.Requests.Auth;
using ExamFlow.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.Web.Controllers;

public class AuthController : Controller
{
    private readonly IAuthApiService _authApiService;
    private readonly ITokenCookieService _tokenCookie;

    public AuthController(IAuthApiService authApiService, ITokenCookieService tokenCookie)
    {
        _authApiService = authApiService;
        _tokenCookie = tokenCookie;
    }

    [HttpGet("/login")]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost("/login")]
    public async Task<IActionResult> Login([FromForm] LoginRequest loginRequest)
    {
        try
        {
            var authResponse = await _authApiService.LoginAsync(loginRequest);
            if (authResponse == null)
            {
                return View();
            }

            // Lưu JWT AccessToken và RefreshToken vào HttpOnly Cookie
            _tokenCookie.SaveTokens(
                authResponse.AccessToken,
                authResponse.RefreshToken,
                authResponse.ExpiresAt);

            if (authResponse.User.Role == "STUDENT")
            {
                return Redirect("/student/library");
            }
            if (authResponse.User.Role == "ADMIN")
            {
                return Redirect("/admin/dashboard");
            }
            return Redirect("/lecturer/repository");
        }
        catch (ApiHttpException apiException)
        {
            ViewData["ErrorMessage"] = apiException.Message;
            return View();
        }
    }

    [HttpGet("/register")]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost("/register")]
    public async Task<IActionResult> Register([FromForm] RegisterRequest registerRequest)
    {
        try
        {
            var registerResponse = await _authApiService.RegisterAsync(registerRequest);
            ViewData["SuccessMessage"] = registerResponse?.Message ?? "Đăng ký thành công.";
            return RedirectToAction(nameof(VerifyEmail));
        }
        catch (ApiHttpException apiException)
        {
            ViewData["ErrorMessage"] = apiException.Message;
            return View();
        }
    }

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
    public async Task<IActionResult> Logout()
    {
        try
        {
            await _authApiService.LogoutAsync();
        }
        catch
        {
            // Bỏ qua nếu Backend API chưa chạy, vẫn xóa Cookie ở FE
        }

        _tokenCookie.ClearTokens();
        return RedirectToAction(nameof(Login));
    }
}
