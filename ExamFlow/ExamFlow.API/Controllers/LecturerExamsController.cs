using System.Security.Claims;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "LECTURER")]
[Route("api/lecturer/exams")]
public class LecturerExamsController : ControllerBase
{
    private readonly ILecturerExamService _examService;

    public LecturerExamsController(ILecturerExamService examService)
    {
        _examService = examService;
    }

    [HttpGet("/api/lecturer/exams")]
    public async Task<ActionResult<PagedResultDto<LecturerExamSummaryDto>>> GetMyExams(
        [FromQuery] long? folderId,
        [FromQuery] string? visibility,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _examService.GetMyExamsAsync(GetLecturerId(), folderId, visibility, q, page, pageSize, cancellationToken));
    }

    [HttpGet("/api/lecturer/exams/public-stats")]
    public async Task<ActionResult<List<PublicExamStatDto>>> GetPublicStats(CancellationToken cancellationToken)
    {
        return Ok(await _examService.GetPublicStatsAsync(GetLecturerId(), cancellationToken));
    }

    [HttpGet("/api/lecturer/exams/{id:long}")]
    public async Task<ActionResult<LecturerExamDetailDto>> GetExamDetail(long id, CancellationToken cancellationToken)
    {
        return Ok(await _examService.GetDetailAsync(GetLecturerId(), id, cancellationToken));
    }

    [HttpGet("/api/lecturer/exams/{id:long}/analytics")]
    public async Task<ActionResult<List<QuestionAnalyticsDto>>> GetExamAnalytics(long id, CancellationToken cancellationToken)
    {
        return Ok(await _examService.GetExamAnalyticsAsync(GetLecturerId(), id, cancellationToken));
    }

    [HttpPatch("/api/lecturer/exams/{id:long}/move")]
    public async Task<IActionResult> MoveExam(long id, [FromBody] MoveExamRequestDto request, CancellationToken cancellationToken)
    {
        await _examService.MoveAsync(GetLecturerId(), id, request, cancellationToken);
        return NoContent();
    }

    [HttpPatch("/api/lecturer/exams/{id:long}/visibility")]
    public async Task<IActionResult> UpdateExamVisibility(long id, [FromBody] UpdateVisibilityRequestDto request, CancellationToken cancellationToken)
    {
        await _examService.UpdateVisibilityAsync(GetLecturerId(), id, request, cancellationToken);
        return NoContent();
    }

    [HttpPost("/api/lecturer/exams/{id:long}/clone")]
    public async Task<ActionResult<LecturerExamSummaryDto>> CloneExam(long id, [FromBody] CloneExamRequestDto? request, CancellationToken cancellationToken)
    {
        LecturerExamSummaryDto created = await _examService.CloneAsync(GetLecturerId(), id, request, cancellationToken);
        return StatusCode(201, created);
    }

    [HttpDelete("/api/lecturer/exams/{id:long}")]
    public async Task<IActionResult> SoftDeleteExam(long id, CancellationToken cancellationToken)
    {
        await _examService.SoftDeleteAsync(GetLecturerId(), id, cancellationToken);
        return NoContent();
    }

    [HttpPatch("/api/lecturer/exams/bulk-move")]
    public async Task<ActionResult<BulkActionResultDto>> BulkMoveExams(
        [FromBody] BulkMoveExamsRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _examService.BulkMoveAsync(GetLecturerId(), request, cancellationToken));
    }

    [HttpPatch("/api/lecturer/exams/bulk-visibility")]
    public async Task<ActionResult<BulkActionResultDto>> BulkUpdateExamsVisibility(
        [FromBody] BulkVisibilityExamsRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _examService.BulkUpdateVisibilityAsync(GetLecturerId(), request, cancellationToken));
    }

    [HttpPost("/api/lecturer/exams/bulk-delete")]
    public async Task<ActionResult<BulkActionResultDto>> BulkSoftDeleteExams(
        [FromBody] BulkDeleteExamsRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _examService.BulkSoftDeleteAsync(GetLecturerId(), request, cancellationToken));
    }

    [HttpPost("/api/lecturer/exams/{id:long}/request-review")]
    public async Task<IActionResult> RequestExamReview(long id, CancellationToken cancellationToken)
    {
        await _examService.RequestModerationReviewAsync(GetLecturerId(), id, cancellationToken);
        return NoContent();
    }

    private long GetLecturerId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
