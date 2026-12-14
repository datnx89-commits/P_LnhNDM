using System.Data;
using ExamFlow.Application.Common;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public sealed class StudentExamActionRepository(ExamFlowDbContext db) : IStudentExamActionRepository
{
    public async Task<T> ExecuteInTransactionAsync<T>(
        IsolationLevel isolationLevel,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = isolationLevel == IsolationLevel.Unspecified
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : await db.Database.BeginTransactionAsync(isolationLevel, cancellationToken);

        var result = await action(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<Exam?> GetPublicExamReadOnlyAsync(long examId, CancellationToken cancellationToken = default)
    {
        var visible = await db.VPublicLibraryExams.AsNoTracking()
            .AnyAsync(e => e.ExamId == examId, cancellationToken);
        if (!visible)
            return null;

        return await db.Exams.AsNoTracking()
            .SingleOrDefaultAsync(e => e.Id == examId
                && e.Visibility == "PUBLIC"
                && !e.IsModeratedHidden
                && e.DeletedAt == null, cancellationToken);
    }

    public Task<List<ExamQuestion>> GetExamQuestionsWithOptionsReadOnlyAsync(
        long examId, CancellationToken cancellationToken = default) =>
        db.ExamQuestions.AsNoTracking()
            .Where(q => q.ExamId == examId)
            .Include(q => q.QuestionOptions)
            .OrderBy(q => q.QuestionOrder).ThenBy(q => q.Id)
            .ToListAsync(cancellationToken);

    public async Task AddAttemptAsync(ExamAttempt attempt, CancellationToken cancellationToken = default)
    {
        db.ExamAttempts.Add(attempt);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<ExamAttempt?> GetAttemptReadOnlyAsync(long attemptId, CancellationToken cancellationToken = default) =>
        db.ExamAttempts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == attemptId, cancellationToken);

    public async Task<bool> TryMarkAttemptSubmittedAsync(
        long attemptId,
        long studentId,
        DateTime submittedAt,
        int? correctCount,
        decimal? scorePercentage,
        string snapshotJson,
        CancellationToken cancellationToken = default)
    {
        var updated = await db.ExamAttempts
            .Where(a => a.Id == attemptId && a.StudentId == studentId && a.Status == "IN_PROGRESS")
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.Status, "SUBMITTED")
                .SetProperty(a => a.SubmittedAt, submittedAt)
                .SetProperty(a => a.CorrectCount, correctCount)
                .SetProperty(a => a.ScorePercentage, scorePercentage)
                .SetProperty(a => a.QuestionOrderSnapshot, snapshotJson),
                cancellationToken);

        return updated == 1;
    }

    public async Task ReplaceAttemptAnswersAsync(
        long attemptId, IEnumerable<AttemptAnswer> answers,
        CancellationToken cancellationToken = default)
    {
        var answerIds = db.AttemptAnswers.Where(a => a.AttemptId == attemptId).Select(a => a.Id);
        await db.AttemptAnswerOptions.Where(o => answerIds.Contains(o.AttemptAnswerId))
            .ExecuteDeleteAsync(cancellationToken);
        await db.AttemptAnswers.Where(a => a.AttemptId == attemptId)
            .ExecuteDeleteAsync(cancellationToken);
        db.AttemptAnswers.AddRange(answers);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task IncrementOnlineAttemptCountAsync(long examId, CancellationToken cancellationToken = default) =>
        db.Exams.Where(e => e.Id == examId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(e => e.OnlineAttemptCount, e => e.OnlineAttemptCount + 1),
                cancellationToken);

    public Task IncrementPdfDownloadCountAsync(long examId, CancellationToken cancellationToken = default) =>
        db.Exams.Where(e => e.Id == examId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(e => e.PdfDownloadCount, e => e.PdfDownloadCount + 1),
                cancellationToken);

    public async Task AcquireOfflineLockAsync(
        long studentId, long examId, string keyHash, CancellationToken cancellationToken = default)
    {
        if (!db.Database.IsSqlServer())
            return;

        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = db.Database.CurrentTransaction!.GetDbTransaction();
        command.CommandText = """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock
                @Resource = @resource,
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 10000;
            SELECT @result;
            """;
        var resource = command.CreateParameter();
        resource.ParameterName = "@resource";
        resource.Value = $"student-offline:{studentId}:{examId}:{keyHash}";
        command.Parameters.Add(resource);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is not int status || status < 0)
            throw new AppException(409, "Không thể khóa lượt đối chiếu, vui lòng thử lại.");
    }

    public Task<ExamAttempt?> FindOfflineAttemptByKeyAsync(
        long studentId, long examId, string keyHash, CancellationToken cancellationToken = default) =>
        db.ExamAttempts.AsNoTracking()
            .Where(a => a.StudentId == studentId
                && a.ExamId == examId
                && a.AttemptMode == "OFFLINE_CHECK"
                && a.QuestionOrderSnapshot != null
                && a.QuestionOrderSnapshot.Contains(keyHash))
            .OrderByDescending(a => a.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<AttemptAnswer>> GetAttemptAnswersWithOptionsReadOnlyAsync(
        long attemptId, CancellationToken cancellationToken = default) =>
        db.AttemptAnswers.AsNoTracking()
            .Where(a => a.AttemptId == attemptId)
            .Include(a => a.AttemptAnswerOptions)
            .ToListAsync(cancellationToken);
}
