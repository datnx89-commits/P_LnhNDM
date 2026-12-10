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
    public async Task<IActionResult> Users(string? q, string? role)
    {
        ViewBag.Users = await _adminApi.GetUsersAsync(q, role);
        ViewBag.Query = q;
        ViewBag.Role = role;
        return View();
    }

    [HttpGet("/admin/categories")]
    public async Task<IActionResult> Categories()
    {
        ViewBag.Subjects = await _adminApi.GetSubjectsAsync();
        ViewBag.GradeLevels = await _adminApi.GetGradeLevelsAsync();
        return View();
    }

    [HttpGet("/admin/public-exams")]
    public async Task<IActionResult> PublicExams()
    {
        ViewBag.Exams = await _adminApi.GetPublicExamsAsync();
        return View();
    }

    [HttpGet("/admin/reports")]
    public async Task<IActionResult> Reports()
    {
        ViewBag.Reports = await _adminApi.GetReportsAsync();
        return View();
    }

    [HttpGet("/admin/audit-logs")]
    public async Task<IActionResult> AuditLogs()
    {
        ViewBag.AuditLogs = await _adminApi.GetAuditLogsAsync();
        return View();
    }
}
