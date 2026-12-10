using ExamFlow.Application.DTOs.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/student/bookmarks")]
public class StudentBookmarksController : StudentControllerBase
{
    private readonly IStudentBookmarkService _bookmarkService;

    public StudentBookmarksController(IStudentBookmarkService bookmarkService)
    {
        _bookmarkService = bookmarkService;
    }

    /// <summary>Endpoint #71 (UC41): List bookmarked public exams.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResponseDto<StudentLibraryExamSummaryResponseDto>>> GetBookmarks(
        [FromQuery] long? subjectId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId = null,
        CancellationToken cancellationToken = default)
    {
        var studentId = ResolveStudentId(headerStudentId);
        if (studentId <= 0)
        {
            return ProblemResponse(401, "UNAUTHORIZED", "Chưa xác thực sinh viên", "Thiếu thông tin định danh sinh viên.");
        }

        var result = await _bookmarkService.GetBookmarksAsync(studentId, subjectId, page, pageSize, cancellationToken);
        return Ok(result);
    }

    /// <summary>Endpoint #72 (UC41): Idempotent bookmark of a public exam.</summary>
    [HttpPut("{examId:long}")]
    public async Task<IActionResult> PutBookmark(
        long examId,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId = null,
        CancellationToken cancellationToken = default)
    {
        var studentId = ResolveStudentId(headerStudentId);
        if (studentId <= 0)
        {
            return ProblemResponse(401, "UNAUTHORIZED", "Chưa xác thực sinh viên", "Thiếu thông tin định danh sinh viên.");
        }

        var ok = await _bookmarkService.PutBookmarkAsync(studentId, examId, cancellationToken);
        if (!ok)
        {
            return ProblemResponse(404, "EXAM_NOT_FOUND", "Không tìm thấy đề công khai", "Đề không tồn tại hoặc đã bị ẩn.");
        }

        return NoContent();
    }

    /// <summary>Endpoint #73 (UC41): Remove bookmark.</summary>
    [HttpDelete("{examId:long}")]
    public async Task<IActionResult> DeleteBookmark(
        long examId,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId = null,
        CancellationToken cancellationToken = default)
    {
        var studentId = ResolveStudentId(headerStudentId);
        if (studentId <= 0)
        {
            return ProblemResponse(401, "UNAUTHORIZED", "Chưa xác thực sinh viên", "Thiếu thông tin định danh sinh viên.");
        }

        var removed = await _bookmarkService.DeleteBookmarkAsync(studentId, examId, cancellationToken);
        if (!removed)
        {
            return ProblemResponse(404, "BOOKMARK_NOT_FOUND", "Không tìm thấy mục đã lưu", "Đề này chưa được lưu trong danh sách yêu thích.");
        }

        return NoContent();
    }
}
