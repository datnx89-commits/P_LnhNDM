using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IStudentErrorReportRepository
{
    Task<(List<ExamErrorReport> Items, int TotalCount)> GetByReporterAsync(
        long reporterId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<bool> HasPendingReportAsync(
        long reporterId,
        long? examId,
        long? questionId,
        CancellationToken cancellationToken = default);

    Task<bool> QuestionBelongsToExamAsync(
        long examId,
        long questionId,
        CancellationToken cancellationToken = default);

    Task AddReportAsync(
        ExamErrorReport report,
        Notification? notification,
        CancellationToken cancellationToken = default);
}
