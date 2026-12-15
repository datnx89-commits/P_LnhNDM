using System.Security.Claims;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "STUDENT")]
[Route("api/student/bookmarks")]
public sealed class StudentBookmarksController(IStudentBookmarksService bookmarks) : ControllerBase
{
    private long StudentId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public Task<PagedResultDto<StudentExamSummaryDto>> Get(
        [FromQuery] long? subjectId, [FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        bookmarks.SearchAsync(StudentId, subjectId, q, page, pageSize, cancellationToken);

    [HttpPut("{examId:long}")]
    public async Task<IActionResult> Save(long examId, CancellationToken cancellationToken)
    {
        await bookmarks.SaveAsync(StudentId, examId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{examId:long}")]
    public async Task<IActionResult> Delete(long examId, CancellationToken cancellationToken)
    {
        await bookmarks.DeleteAsync(StudentId, examId, cancellationToken);
        return NoContent();
    }
}
