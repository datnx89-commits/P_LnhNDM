using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IStudentInsightsService
{
    Task<PagedResultDto<StudentAttemptSummaryDto>> GetAttemptsAsync(long studentId, long? subjectId, string? mode, int page, int pageSize, CancellationToken cancellationToken);
    Task<PagedResultDto<StudentAttemptSummaryDto>> SearchAttemptsAsync(long studentId, long? subjectId, string? mode, string? query, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken cancellationToken);
    Task<StudentAttemptDetailDto> GetAttemptAsync(long studentId, long attemptId, CancellationToken cancellationToken);
    Task<IReadOnlyList<StudentAttemptSummaryDto>> GetInProgressAsync(long studentId, CancellationToken cancellationToken);
    Task<StudentDashboardDto> GetDashboardAsync(long studentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<StudentSubjectStatsDto>> GetStatsAsync(long studentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<StudentSubjectStatsDto>> GetStatsAsync(long studentId, DateTime? from, DateTime? to, CancellationToken cancellationToken);
}
