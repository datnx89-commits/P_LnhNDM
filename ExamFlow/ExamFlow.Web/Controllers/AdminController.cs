using ExamFlow.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.Web.Controllers;

public class AdminController : Controller
{
    private readonly IAdminApiService _adminApi;

    public AdminController(IAdminApiService adminApi)
    {
        _adminApi = adminApi;
    }
    [HttpGet("/admin/dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var dashboard = await _adminApi.GetDashboardAsync();
        return View(dashboard);
    }

    [HttpGet("/admin/users")]
    public IActionResult Users() => View();

    [HttpGet("/admin/categories")]
    public IActionResult Categories() => View();

    [HttpGet("/admin/public-exams")]
    public IActionResult PublicExams() => View();

    [HttpGet("/admin/reports")]
    public IActionResult Reports() => View();

    [HttpGet("/admin/audit-logs")]
    public IActionResult AuditLogs() => View();
}
