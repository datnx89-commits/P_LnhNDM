using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IStudentErrorReportsRepository
{
    Task<IReadOnlyList<ExamErrorReport>> GetByReporterAsync(
        long reporterId, CancellationToken cancellationToken = default);

    Task<bool> IsPublicQuestionAvailableAsync(long examId, long questionId, CancellationToken cancellationToken = default);

    Task<bool> IsPublicExamAvailableAsync(long examId, CancellationToken cancellationToken = default);

    Task<bool> HasPendingReportAsync(long reporterId, long examId, long questionId, CancellationToken cancellationToken = default);

    Task<bool> TryAddReportAsync(ExamErrorReport report, CancellationToken cancellationToken = default);

    Task<(long OwnerId, string Title)?> GetExamOwnerAsync(long examId, CancellationToken cancellationToken = default);

    Task<List<long>> GetActiveAdminIdsAsync(CancellationToken cancellationToken = default);

    Task<bool> WithdrawPendingAsync(long reporterId, long reportId, CancellationToken cancellationToken = default);
}
