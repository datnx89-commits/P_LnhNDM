using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public sealed class StudentErrorReportsRepository(ExamFlowDbContext db) : IStudentErrorReportsRepository
{
    public async Task<IReadOnlyList<ExamErrorReport>> GetByReporterAsync(
        long reporterId, CancellationToken cancellationToken = default) =>
        await db.ExamErrorReports.AsNoTracking()
            .Where(r => r.ReporterId == reporterId)
            .Include(r => r.Exam)
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .ToListAsync(cancellationToken);

    public Task<bool> IsPublicQuestionAvailableAsync(
        long examId, long questionId, CancellationToken cancellationToken = default) =>
        db.ExamQuestions.AsNoTracking()
            .AnyAsync(q => q.Id == questionId && q.ExamId == examId
                && db.Exams.Any(e => e.Id == q.ExamId
                    && e.Visibility == "PUBLIC"
                    && !e.IsModeratedHidden
                    && e.DeletedAt == null), cancellationToken);

    public Task<bool> IsPublicExamAvailableAsync(long examId, CancellationToken cancellationToken = default) =>
        db.Exams.AsNoTracking()
            .AnyAsync(e => e.Id == examId
                && e.Visibility == "PUBLIC"
                && !e.IsModeratedHidden
                && e.DeletedAt == null, cancellationToken);

    public Task<bool> HasPendingReportAsync(
        long reporterId, long examId, long questionId, CancellationToken cancellationToken = default) =>
        db.ExamErrorReports.AsNoTracking()
            .AnyAsync(r => r.ReporterId == reporterId
                && r.ExamId == examId
                && r.QuestionId == questionId
                && r.Status == "PENDING", cancellationToken);

    public async Task<bool> TryAddReportAsync(ExamErrorReport report, CancellationToken cancellationToken = default)
    {
        db.ExamErrorReports.Add(report);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<(long OwnerId, string Title)?> GetExamOwnerAsync(long examId, CancellationToken cancellationToken = default)
    {
        var info = await db.Exams.AsNoTracking()
            .Where(e => e.Id == examId)
            .Select(e => new { e.OwnerId, e.Title })
            .FirstOrDefaultAsync(cancellationToken);
        return info is null ? null : (info.OwnerId, info.Title);
    }

    public Task<List<long>> GetActiveAdminIdsAsync(CancellationToken cancellationToken = default) =>
        db.Users.AsNoTracking()
            .Where(u => u.Role == "ADMIN" && u.Status == "ACTIVE")
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

    public async Task<bool> WithdrawPendingAsync(long reporterId, long reportId, CancellationToken cancellationToken = default) =>
        await db.ExamErrorReports
            .Where(r => r.Id == reportId && r.ReporterId == reporterId && r.Status == "PENDING")
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, "WITHDRAWN")
                .SetProperty(r => r.UpdatedAt, DateTime.UtcNow), cancellationToken) == 1;

    private static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 }
        || (ex.InnerException?.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase) ?? false);
}
