using ExamFlow.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.Web.Controllers;

public class AccountController : Controller
{
    private readonly IProfileNotificationApiService _accountApi;

    public AccountController(IProfileNotificationApiService accountApi)
    {
        _accountApi = accountApi;
    }

    [HttpGet("/profile")]
    public IActionResult Profile() => View();

    [HttpGet("/notifications")]
    public IActionResult Notifications() => View();
}
