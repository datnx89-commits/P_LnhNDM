using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

// Endpoint công khai cho trang Landing (khách chưa đăng nhập vẫn xem được đề & bộ đề PUBLIC thật từ DB).
[ApiController]
[AllowAnonymous]
[Route("api/public/library")]
public sealed class PublicLibraryController(IStudentLibraryService library) : ControllerBase
{
    [HttpGet("exams")]
    public Task<PagedResultDto<StudentExamSummaryDto>> GetExams(
        [FromQuery] StudentLibraryQueryDto query, CancellationToken cancellationToken) =>
        library.GetExamsAsync(0, query, cancellationToken);

    [HttpGet("collections")]
    public Task<PagedResultDto<StudentCollectionSummaryDto>> GetCollections(
        [FromQuery] StudentLibraryQueryDto query, CancellationToken cancellationToken) =>
        library.GetCollectionsAsync(query, cancellationToken);

    [HttpGet("exams/{id:long}")]
    public Task<StudentExamDetailDto> GetExam(long id, CancellationToken cancellationToken) =>
        library.GetExamAsync(0, id, cancellationToken);

    [HttpGet("collections/{id:long}")]
    public Task<StudentCollectionDetailDto> GetCollection(long id, CancellationToken cancellationToken) =>
        library.GetCollectionAsync(0, id, cancellationToken);
}
