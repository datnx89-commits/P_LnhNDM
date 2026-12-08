using System.Security.Claims;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/student/exams")]
public class StudentExamsController : ControllerBase
{
    private const string StudentRole = "STUDENT";

    private readonly IStudentExamService _studentExamService;
    private readonly IHostEnvironment _environment;
    private readonly IConfiguration _configuration;

    public StudentExamsController(
        IStudentExamService studentExamService,
        IHostEnvironment environment,
        IConfiguration configuration)
    {
        _studentExamService = studentExamService;
        _environment = environment;
        _configuration = configuration;
    }

    /// <summary>UC34: List active grade levels for library filtering.</summary>
    [HttpGet("grade-levels")]
    public async Task<ActionResult<List<GradeLevelDto>>> GetGradeLevels(
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveStudent(headerStudentId, requireIdentity: false, out _, out var authError))
        {
            return authError!;
        }

        var grades = await _studentExamService.GetActiveGradeLevelsAsync(cancellationToken);
        return Ok(grades);
    }

    /// <summary>UC34: List folders that contain public exams, optionally filtered by subject/grade.</summary>
    [HttpGet("folders")]
    public async Task<ActionResult<List<StudentFolderDto>>> GetPublicFolders(
        [FromQuery] long? subjectId,
        [FromQuery] long? gradeLevelId,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveStudent(headerStudentId, requireIdentity: false, out _, out var authError))
        {
            return authError!;
        }

        var folders = await _studentExamService.GetPublicFoldersAsync(subjectId, gradeLevelId, cancellationToken);
        return Ok(folders);
    }

    /// <summary>UC34: Search and filter public exams in the library.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResultDto<PublicExamSummaryDto>>> SearchPublicExams(
        [FromQuery] PublicExamFilterRequest filter,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveStudent(headerStudentId, requireIdentity: true, out var studentId, out var authError))
        {
            return authError!;
        }

        var result = await _studentExamService.SearchPublicExamsAsync(studentId, filter, cancellationToken);
        return Ok(result);
    }

    /// <summary>UC35: View public exam detail (without exposing answer keys).</summary>
    [HttpGet("{examId:long}")]
    public async Task<ActionResult<PublicExamDetailDto>> GetExamDetail(
        long examId,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveStudent(headerStudentId, requireIdentity: true, out var studentId, out var authError))
        {
            return authError!;
        }

        var detail = await _studentExamService.GetPublicExamDetailAsync(studentId, examId, cancellationToken);
        if (detail is null)
        {
            return NotFound(new { message = "Public exam not found or no longer available." });
        }

        return Ok(detail);
    }

    /// <summary>UC41: Get the student's bookmarked exams list.</summary>
    [HttpGet("bookmarks")]
    public async Task<ActionResult<List<PublicExamSummaryDto>>> GetBookmarks(
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveStudent(headerStudentId, requireIdentity: true, out var studentId, out var authError))
        {
            return authError!;
        }

        var bookmarks = await _studentExamService.GetBookmarkedExamsAsync(studentId, cancellationToken);
        return Ok(bookmarks);
    }

    /// <summary>UC41: Get total count of active bookmarked exams for the student.</summary>
    [HttpGet("bookmarks/count")]
    public async Task<ActionResult<int>> GetBookmarkCount(
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveStudent(headerStudentId, requireIdentity: true, out var studentId, out var authError))
        {
            return authError!;
        }

        var count = await _studentExamService.GetBookmarkedExamCountAsync(studentId, cancellationToken);
        return Ok(count);
    }

    /// <summary>UC41: Bookmark a public exam.</summary>
    [HttpPost("{examId:long}/bookmark")]
    public async Task<IActionResult> AddBookmark(
        long examId,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveStudent(headerStudentId, requireIdentity: true, out var studentId, out var authError))
        {
            return authError!;
        }

        var added = await _studentExamService.AddBookmarkAsync(studentId, examId, cancellationToken);
        if (!added)
        {
            return NotFound(new { message = "Public exam not found or no longer available." });
        }

        return Ok(new { message = "Exam bookmarked." });
    }

    /// <summary>UC41: Remove an exam from the student's bookmarks.</summary>
    [HttpDelete("{examId:long}/bookmark")]
    public async Task<IActionResult> RemoveBookmark(
        long examId,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveStudent(headerStudentId, requireIdentity: true, out var studentId, out var authError))
        {
            return authError!;
        }

        var removed = await _studentExamService.RemoveBookmarkAsync(studentId, examId, cancellationToken);
        if (!removed)
        {
            return NotFound(new { message = "Bookmark not found." });
        }

        return Ok(new { message = "Bookmark removed." });
    }

    /// <summary>UC43: Submit an error report on a public exam or question.</summary>
    [HttpPost("error-reports")]
    public async Task<ActionResult<ErrorReportResultDto>> SubmitErrorReport(
        [FromBody] CreateErrorReportRequest request,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveStudent(headerStudentId, requireIdentity: true, out var studentId, out var authError))
        {
            return authError!;
        }

        var result = await _studentExamService.SubmitErrorReportAsync(studentId, request, cancellationToken);
        if (!result.Success)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return Ok(result.Report);
    }

    /// <summary>
    /// BR-03: Enforce STUDENT role via JWT claims. Header fallback is strictly restricted to Development
    /// when DemoAuth:AllowStudentHeaderFallback is enabled (until full Login/JWT UI is merged).
    /// </summary>
    private bool TryResolveStudent(long? headerStudentId, bool requireIdentity, out long studentId, out ActionResult? errorResult)
    {
        studentId = 0;
        errorResult = null;

        if (User.Identity?.IsAuthenticated == true)
        {
            var isStudent = User.Claims.Any(c =>
                (c.Type == ClaimTypes.Role || string.Equals(c.Type, "role", StringComparison.OrdinalIgnoreCase)) &&
                string.Equals(c.Value, StudentRole, StringComparison.OrdinalIgnoreCase));

            if (!isStudent)
            {
                errorResult = StatusCode(StatusCodes.Status403Forbidden, new { message = "Access denied. STUDENT role is required (BR-03)." });
                return false;
            }

            var claimValue = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (long.TryParse(claimValue, out var claimId) && claimId > 0)
            {
                studentId = claimId;
                return true;
            }

            errorResult = Unauthorized(new { message = "Authenticated token does not contain a valid user identifier." });
            return false;
        }

        var allowDevFallback = _environment.IsDevelopment() &&
                               _configuration.GetValue<bool>("DemoAuth:AllowStudentHeaderFallback");

        if (!allowDevFallback)
        {
            errorResult = Unauthorized(new { message = "Authentication as STUDENT is required (BR-03)." });
            return false;
        }

        if (headerStudentId.HasValue && headerStudentId.Value > 0)
        {
            studentId = headerStudentId.Value;
            return true;
        }

        if (!requireIdentity)
        {
            return true;
        }

        errorResult = BadRequest(new { message = "Valid student identity is required." });
        return false;
    }
}
