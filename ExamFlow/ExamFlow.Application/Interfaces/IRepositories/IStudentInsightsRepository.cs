using ExamFlow.Application.DTOs.Student;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IStudentInsightsRepository
{
    Task<(IReadOnlyList<StudentAttemptSummaryDto> Items, int Total)> GetAttemptsAsync(
        long studentId, long? subjectId, string? mode, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<ExamAttempt?> GetAttemptDetailAsync(long attemptId, CancellationToken cancellationToken = default);

    Task<(int CompletedCount, decimal? AverageScore)> GetDashboardSummaryAsync(
        long studentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentSubjectStatsDto>> GetSubjectStatsAsync(
        long studentId, CancellationToken cancellationToken = default);
}
