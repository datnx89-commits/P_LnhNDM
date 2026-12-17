using System.Security.Claims;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "LECTURER")]
[Route("api/lecturer/error-reports")]
public class LecturerErrorReportsController : ControllerBase
{
    private readonly ILecturerErrorReportService _reportService;

    public LecturerErrorReportsController(ILecturerErrorReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("/api/lecturer/error-reports")]
    public async Task<ActionResult<List<LecturerErrorReportDto>>> GetReports(
        [FromQuery] string? status,
        [FromQuery] long? examId,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _reportService.GetReportsAsync(GetLecturerId(), status, examId, cancellationToken));
    }

    [HttpPatch("/api/lecturer/error-reports/{id:long}")]
    public async Task<ActionResult<LecturerErrorReportDto>> HandleReport(
        long id,
        [FromBody] HandleErrorReportRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _reportService.HandleReportAsync(GetLecturerId(), id, request, cancellationToken));
    }

    private long GetLecturerId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
