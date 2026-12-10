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
    public async Task<IActionResult> Profile()
    {
        ViewBag.Profile = await _accountApi.GetProfileAsync();
        return View();
    }

    [HttpGet("/notifications")]
    public async Task<IActionResult> Notifications()
    {
        ViewBag.Notifications = await _accountApi.GetNotificationsAsync();
        return View();
    }
}
