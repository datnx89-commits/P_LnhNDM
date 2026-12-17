using System.Security.Claims;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "LECTURER")]
[Route("api/lecturer/dashboard")]
public class LecturerDashboardController : ControllerBase
{
    private readonly ILecturerDashboardService _dashboardService;

    public LecturerDashboardController(ILecturerDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("/api/lecturer/dashboard")]
    public async Task<ActionResult<LecturerDashboardResponseDto>> GetDashboard(CancellationToken cancellationToken)
    {
        long lecturerId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        LecturerDashboardResponseDto result = await _dashboardService.GetDashboardAsync(lecturerId, cancellationToken);
        return Ok(result);
    }
}
