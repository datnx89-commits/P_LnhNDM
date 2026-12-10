using ExamFlow.Application.DTOs.Common;
using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IStudentBookmarkService
{
    Task<PagedResponseDto<StudentLibraryExamSummaryResponseDto>> GetBookmarksAsync(
        long studentId,
        long? subjectId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<bool> PutBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default);
    Task<bool> DeleteBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default);
}
