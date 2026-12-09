using ExamFlow.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.Web.Controllers;

public class AccountController : Controller
{
    [HttpGet("/profile")]
    public IActionResult Profile() => View();

    [HttpGet("/notifications")]
    public IActionResult Notifications() => View();
}
