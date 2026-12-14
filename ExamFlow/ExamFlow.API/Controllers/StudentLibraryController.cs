using System.Security.Claims;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "STUDENT")]
[Route("api/student/library")]
public sealed class StudentLibraryController(
    IStudentLibraryService library, IStudentExamActionService actions) : ControllerBase
{
    private long StudentId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("exams")]
    public Task<PagedResultDto<StudentExamSummaryDto>> GetExams(
        [FromQuery] StudentLibraryQueryDto query, CancellationToken cancellationToken) =>
        library.GetExamsAsync(StudentId, query, cancellationToken);

    [HttpGet("collections")]
    public Task<PagedResultDto<StudentCollectionSummaryDto>> GetCollections(
        [FromQuery] StudentLibraryQueryDto query, CancellationToken cancellationToken) =>
        library.GetCollectionsAsync(query, cancellationToken);

    [HttpGet("collections/{id:long}")]
    public Task<StudentCollectionDetailDto> GetCollection(long id, CancellationToken cancellationToken) =>
        library.GetCollectionAsync(StudentId, id, cancellationToken);

    [HttpGet("exams/{id:long}")]
    public Task<StudentExamDetailDto> GetExam(long id, CancellationToken cancellationToken) =>
        library.GetExamAsync(StudentId, id, cancellationToken);

    [HttpPost("exams/{id:long}/export-pdf")]
    [EnableRateLimiting("StudentPdf")]
    public async Task<IActionResult> ExportPdf(
        long id, [FromBody] ExportStudentExamPdfDto request, CancellationToken cancellationToken)
    {
        var bytes = await actions.ExportPdfAsync(StudentId, id, request, cancellationToken);
        return File(bytes, "application/pdf", $"exam-{id}.pdf");
    }

    [HttpGet("exams/{id:long}/answer-key")]
    public Task<StudentAnswerKeyDto> GetAnswerKey(long id, CancellationToken cancellationToken) =>
        actions.GetAnswerKeyAsync(id, cancellationToken);

    [HttpPost("exams/{id:long}/offline-check")]
    public async Task<ActionResult<StudentSubmissionDto>> CheckOffline(
        long id, [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
        [FromBody] SubmitStudentAttemptDto request, CancellationToken cancellationToken)
    {
        var result = await actions.CheckOfflineAsync(StudentId, id, idempotencyKey, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }
}
