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

    [HttpGet]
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

    [HttpGet("public-stats")]
    public async Task<ActionResult<List<PublicExamStatDto>>> GetPublicStats(CancellationToken cancellationToken)
    {
        return Ok(await _examService.GetPublicStatsAsync(GetLecturerId(), cancellationToken));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<LecturerExamDetailDto>> GetDetail(long id, CancellationToken cancellationToken)
    {
        return Ok(await _examService.GetDetailAsync(GetLecturerId(), id, cancellationToken));
    }

    [HttpGet("{id:long}/analytics")]
    public async Task<ActionResult<List<QuestionAnalyticsDto>>> GetAnalytics(long id, CancellationToken cancellationToken)
    {
        return Ok(await _examService.GetExamAnalyticsAsync(GetLecturerId(), id, cancellationToken));
    }

    [HttpPatch("{id:long}/move")]
    public async Task<IActionResult> Move(long id, [FromBody] MoveExamRequestDto request, CancellationToken cancellationToken)
    {
        await _examService.MoveAsync(GetLecturerId(), id, request, cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:long}/visibility")]
    public async Task<IActionResult> UpdateVisibility(long id, [FromBody] UpdateVisibilityRequestDto request, CancellationToken cancellationToken)
    {
        await _examService.UpdateVisibilityAsync(GetLecturerId(), id, request, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:long}/clone")]
    public async Task<ActionResult<LecturerExamSummaryDto>> Clone(long id, [FromBody] CloneExamRequestDto? request, CancellationToken cancellationToken)
    {
        LecturerExamSummaryDto created = await _examService.CloneAsync(GetLecturerId(), id, request, cancellationToken);
        return StatusCode(201, created);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> SoftDelete(long id, CancellationToken cancellationToken)
    {
        await _examService.SoftDeleteAsync(GetLecturerId(), id, cancellationToken);
        return NoContent();
    }

    [HttpPatch("bulk-move")]
    public async Task<ActionResult<BulkActionResultDto>> BulkMove(
        [FromBody] BulkMoveExamsRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _examService.BulkMoveAsync(GetLecturerId(), request, cancellationToken));
    }

    [HttpPatch("bulk-visibility")]
    public async Task<ActionResult<BulkActionResultDto>> BulkUpdateVisibility(
        [FromBody] BulkVisibilityExamsRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _examService.BulkUpdateVisibilityAsync(GetLecturerId(), request, cancellationToken));
    }

    [HttpPost("bulk-delete")]
    public async Task<ActionResult<BulkActionResultDto>> BulkSoftDelete(
        [FromBody] BulkDeleteExamsRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _examService.BulkSoftDeleteAsync(GetLecturerId(), request, cancellationToken));
    }

    private long GetLecturerId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
