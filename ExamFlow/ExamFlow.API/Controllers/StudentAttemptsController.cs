using System.Security.Claims;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "STUDENT")]
[Route("api/student/attempts")]
public sealed class StudentAttemptsController(
    IStudentInsightsService insights, IStudentExamActionService actions) : ControllerBase
{
    private long StudentId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("in-progress")]
    public Task<IReadOnlyList<StudentAttemptSummaryDto>> InProgress(CancellationToken cancellationToken) =>
        insights.GetInProgressAsync(StudentId, cancellationToken);

    [HttpGet]
    public Task<PagedResultDto<StudentAttemptSummaryDto>> Get(
        [FromQuery] long? subjectId, [FromQuery] string? mode, [FromQuery] string? q,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        insights.SearchAttemptsAsync(StudentId, subjectId, mode, q, from, to, page, pageSize, cancellationToken);

    [HttpGet("{attemptId:long}")]
    public Task<StudentAttemptDetailDto> GetOne(long attemptId, CancellationToken cancellationToken) =>
        insights.GetAttemptAsync(StudentId, attemptId, cancellationToken);

    [HttpGet("{attemptId:long}/draft")]
    public Task<StudentAttemptDraftDto> GetDraft(long attemptId, CancellationToken cancellationToken) =>
        actions.GetDraftAsync(StudentId, attemptId, cancellationToken);

    [HttpPut("{attemptId:long}/draft")]
    public async Task<IActionResult> SaveDraft(
        long attemptId, [FromBody] SubmitStudentAttemptDto request, CancellationToken cancellationToken)
    {
        await actions.SaveDraftAsync(StudentId, attemptId, request, cancellationToken);
        return NoContent();
    }

    [HttpPost]
    public async Task<ActionResult<StudentAttemptStartedDto>> Start(
        [FromBody] StartStudentAttemptDto request, CancellationToken cancellationToken)
    {
        var result = await actions.StartAsync(StudentId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("{attemptId:long}/submit")]
    public Task<StudentSubmissionDto> Submit(
        long attemptId, [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
        [FromBody] SubmitStudentAttemptDto request, CancellationToken cancellationToken) =>
        actions.SubmitAsync(StudentId, attemptId, idempotencyKey, request, cancellationToken);
}
