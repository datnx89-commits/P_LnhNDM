using System.Data;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IStudentExamActionRepository
{
    Task<T> ExecuteInTransactionAsync<T>(
        IsolationLevel isolationLevel,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken = default);

    Task<Exam?> GetPublicExamReadOnlyAsync(long examId, CancellationToken cancellationToken = default);

    Task<List<ExamQuestion>> GetExamQuestionsWithOptionsReadOnlyAsync(long examId, CancellationToken cancellationToken = default);

    Task AddAttemptAsync(ExamAttempt attempt, CancellationToken cancellationToken = default);

    Task<ExamAttempt?> GetAttemptReadOnlyAsync(long attemptId, CancellationToken cancellationToken = default);

    Task<bool> TryMarkAttemptSubmittedAsync(
        long attemptId,
        long studentId,
        DateTime submittedAt,
        int? correctCount,
        decimal? scorePercentage,
        string snapshotJson,
        CancellationToken cancellationToken = default);

    Task ReplaceAttemptAnswersAsync(long attemptId, IEnumerable<AttemptAnswer> answers,
        CancellationToken cancellationToken = default);

    Task IncrementOnlineAttemptCountAsync(long examId, CancellationToken cancellationToken = default);

    Task IncrementPdfDownloadCountAsync(long examId, CancellationToken cancellationToken = default);

    Task AcquireOfflineLockAsync(long studentId, long examId, string keyHash, CancellationToken cancellationToken = default);

    Task<ExamAttempt?> FindOfflineAttemptByKeyAsync(long studentId, long examId, string keyHash, CancellationToken cancellationToken = default);

    Task<List<AttemptAnswer>> GetAttemptAnswersWithOptionsReadOnlyAsync(long attemptId, CancellationToken cancellationToken = default);
}
