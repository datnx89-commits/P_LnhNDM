using System.Security.Claims;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "STUDENT")]
[Route("api/student")]
public sealed class StudentDashboardController(IStudentInsightsService insights) : ControllerBase
{
    private long StudentId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("dashboard")]
    public Task<StudentDashboardDto> GetDashboard(CancellationToken cancellationToken) =>
        insights.GetDashboardAsync(StudentId, cancellationToken);

    [HttpGet("stats/by-subject")]
    public Task<IReadOnlyList<StudentSubjectStatsDto>> GetStats(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken) =>
        insights.GetStatsAsync(StudentId, from, to, cancellationToken);
}
