using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[Route("api/admin/error-reports")]
public class AdminErrorReportsController : AdminControllerBase
{
    private readonly IAdminErrorReportService _reportService;

    public AdminErrorReportsController(IAdminErrorReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<AdminErrorReportDto>>> GetReports(
        [FromQuery] string? status,
        [FromQuery] string? category,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sort = "-createdAt",
        CancellationToken cancellationToken = default)
    {
        PagedResultDto<AdminErrorReportDto> result = await _reportService.GetReportsAsync(new AdminErrorReportQueryDto
        {
            Status = status,
            Category = category,
            Q = q,
            Page = page,
            PageSize = pageSize,
            Sort = sort
        }, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:long}/exam")]
    public async Task<ActionResult<AdminReportExamReviewDto>> GetReportExam(long id, CancellationToken cancellationToken)
    {
        AdminReportExamReviewDto result = await _reportService.GetReportExamReviewAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPatch("{id:long}")]
    public async Task<ActionResult<AdminErrorReportDto>> ResolveReport(
        long id,
        [FromBody] AdminResolveErrorReportRequestDto request,
        CancellationToken cancellationToken)
    {
        AdminErrorReportDto updated = await _reportService.ResolveReportAsync(
            GetCurrentActorId(),
            GetClientIpAddress(),
            id,
            request,
            cancellationToken);
        return Ok(updated);
    }
}
