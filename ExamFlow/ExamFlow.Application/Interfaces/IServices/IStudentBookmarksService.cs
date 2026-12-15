using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IStudentBookmarksService
{
    Task<PagedResultDto<StudentExamSummaryDto>> GetAsync(long studentId, long? subjectId, int page, int pageSize, CancellationToken cancellationToken);
    Task<PagedResultDto<StudentExamSummaryDto>> SearchAsync(long studentId, long? subjectId, string? query, int page, int pageSize, CancellationToken cancellationToken);
    Task SaveAsync(long studentId, long examId, CancellationToken cancellationToken);
    Task DeleteAsync(long studentId, long examId, CancellationToken cancellationToken);
}
