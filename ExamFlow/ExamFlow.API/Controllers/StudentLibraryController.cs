using ExamFlow.Application.DTOs.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/student/library")]
public class StudentLibraryController : StudentControllerBase
{
    private readonly IStudentLibraryService _libraryService;

    public StudentLibraryController(IStudentLibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    /// <summary>Endpoint #60 (UC34): Search and filter public exams in the library.</summary>
    [HttpGet("exams")]
    public async Task<ActionResult<PagedResponseDto<StudentLibraryExamSummaryResponseDto>>> SearchExams(
        [FromQuery] StudentLibraryExamFilterRequestDto filter,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId,
        CancellationToken cancellationToken)
    {
        var studentId = ResolveStudentId(headerStudentId);
        var result = await _libraryService.SearchPublicExamsAsync(studentId, filter, cancellationToken);
        return Ok(result);
    }

    /// <summary>Endpoint #63 (UC35): View public exam overview &amp; clean question preview (BR-12, BR-13).</summary>
    [HttpGet("exams/{id:long}")]
    public async Task<ActionResult<StudentLibraryExamDetailResponseDto>> GetExamDetail(
        long id,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId,
        CancellationToken cancellationToken)
    {
        var studentId = ResolveStudentId(headerStudentId);
        var detail = await _libraryService.GetPublicExamDetailAsync(studentId, id, cancellationToken);
        if (detail is null)
        {
            return ProblemResponse(404, "EXAM_NOT_FOUND", "Không tìm thấy đề công khai", "Đề không tồn tại hoặc đã bị ẩn.");
        }

        return Ok(detail);
    }

    /// <summary>Endpoint #61 (UC34): Browse and filter public exam collections.</summary>
    [HttpGet("collections")]
    public async Task<ActionResult<PagedResponseDto<StudentCollectionSummaryResponseDto>>> SearchCollections(
        [FromQuery] StudentCollectionFilterRequestDto filter,
        CancellationToken cancellationToken)
    {
        var result = await _libraryService.SearchPublicCollectionsAsync(filter, cancellationToken);
        return Ok(result);
    }

    /// <summary>Endpoint #62 (UC34, BR-15): View public collection detail (hides private/moderated child exams).</summary>
    [HttpGet("collections/{id:long}")]
    public async Task<ActionResult<StudentCollectionDetailResponseDto>> GetCollectionDetail(
        long id,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId,
        CancellationToken cancellationToken)
    {
        var studentId = ResolveStudentId(headerStudentId);
        var detail = await _libraryService.GetPublicCollectionDetailAsync(studentId, id, cancellationToken);
        if (detail is null)
        {
            return ProblemResponse(404, "COLLECTION_NOT_FOUND", "Không tìm thấy bộ đề", "Bộ đề không tồn tại hoặc đã bị ẩn.");
        }

        return Ok(detail);
    }
}
