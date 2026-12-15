using System.Security.Claims;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "STUDENT")]
[Route("api/student/error-reports")]
public sealed class StudentErrorReportsController(IStudentErrorReportsService reports) : ControllerBase
{
    [HttpDelete("{reportId:long}")]
    public async Task<IActionResult> Withdraw(long reportId, CancellationToken cancellationToken)
    {
        var studentId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await reports.WithdrawAsync(studentId, reportId, cancellationToken);
        return NoContent();
    }

    [HttpGet]
    public Task<IReadOnlyList<StudentErrorReportDto>> Get(CancellationToken cancellationToken)
    {
        var studentId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return reports.GetAsync(studentId, cancellationToken);
    }

    [HttpPost]
    public async Task<ActionResult<StudentErrorReportDto>> Create(
        [FromBody] CreateStudentErrorReportDto request, CancellationToken cancellationToken)
    {
        var studentId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var report = await reports.CreateAsync(studentId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, report);
    }
}
