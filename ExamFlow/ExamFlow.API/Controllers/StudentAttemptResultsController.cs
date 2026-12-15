using System.Security.Claims;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "STUDENT")]
[Route("api/student/attempts")]
public sealed class StudentAttemptResultsController(
    IStudentInsightsService insights, IStudentLibraryService library,
    IStudentExamActionService actions, IStudentPdfService pdf) : ControllerBase
{
    [HttpGet("{attemptId:long}/result-pdf")]
    [EnableRateLimiting("StudentPdf")]
    public async Task<IActionResult> ExportResultPdf(long attemptId, CancellationToken cancellationToken)
    {
        var studentId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await insights.GetAttemptAsync(studentId, attemptId, cancellationToken);
        var exam = await library.GetExamAsync(studentId, result.Attempt.ExamId, cancellationToken);
        var key = exam.Exam.AnswerVisibility == "WITH_ANSWERS" && exam.Exam.HasAnswerKey
            ? await actions.GetAnswerKeyAsync(exam.Exam.Id, cancellationToken) : null;
        var bytes = pdf.GenerateResult(result, exam.Questions, key);
        return File(bytes, "application/pdf", $"result-{attemptId}.pdf");
    }
}
