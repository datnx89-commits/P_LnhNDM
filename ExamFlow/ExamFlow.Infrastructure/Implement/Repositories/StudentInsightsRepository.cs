using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public sealed class StudentInsightsRepository(ExamFlowDbContext db) : IStudentInsightsRepository
{
    public Task<(IReadOnlyList<StudentAttemptSummaryDto> Items, int Total)> GetAttemptsAsync(
        long studentId, long? subjectId, string? mode, int page, int pageSize, CancellationToken cancellationToken = default)
        => SearchAttemptsAsync(studentId, subjectId, mode, null, null, null, page, pageSize, cancellationToken);

    public async Task<(IReadOnlyList<StudentAttemptSummaryDto> Items, int Total)> SearchAttemptsAsync(
        long studentId, long? subjectId, string? mode, string? search, DateTime? from, DateTime? to,
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = db.ExamAttempts.AsNoTracking().Where(a => a.StudentId == studentId);
        if (subjectId is long id)
            query = query.Where(a => a.Exam.Folder.SubjectId == id);
        if (mode is not null)
            query = query.Where(a => a.AttemptMode == mode);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(a => a.Exam.Title.Contains(search));
        if (from.HasValue)
            query = query.Where(a => a.StartedAt >= from.Value);
        if (to.HasValue)
            query = query.Where(a => a.StartedAt < to.Value.AddDays(1));

        var total = await query.CountAsync(cancellationToken);
        var attempts = await query.OrderByDescending(a => a.StartedAt).ThenByDescending(a => a.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(a => new
            {
                a.Id,
                a.ExamId,
                a.Exam.Title,
                a.Exam.Visibility,
                a.Exam.AnswerVisibility,
                a.Exam.IsModeratedHidden,
                a.Exam.DeletedAt,
                a.AttemptMode,
                a.Status,
                a.TotalQuestions,
                a.CorrectCount,
                a.ScorePercentage,
                a.StartedAt,
                a.SubmittedAt
            }).ToListAsync(cancellationToken);

        var items = attempts.Select(a => new StudentAttemptSummaryDto(
            a.Id, a.ExamId,
            a.Visibility == "PUBLIC" && !a.IsModeratedHidden && a.DeletedAt == null
                ? a.Title : "Đề không còn khả dụng",
            a.AttemptMode, a.Status, a.TotalQuestions,
            a.Visibility == "PUBLIC" && !a.IsModeratedHidden && a.DeletedAt == null
                && a.AnswerVisibility == "WITH_ANSWERS" ? a.CorrectCount : null,
            a.Visibility == "PUBLIC" && !a.IsModeratedHidden && a.DeletedAt == null
                && a.AnswerVisibility == "WITH_ANSWERS" ? a.ScorePercentage : null,
            a.StartedAt, a.SubmittedAt)).ToList();

        return (items, total);
    }

    public Task<ExamAttempt?> GetAttemptDetailAsync(long attemptId, CancellationToken cancellationToken = default) =>
        db.ExamAttempts.AsNoTracking()
            .Include(a => a.Exam)
            .Include(a => a.AttemptAnswers)
                .ThenInclude(a => a.AttemptAnswerOptions)
            .SingleOrDefaultAsync(a => a.Id == attemptId, cancellationToken);

    public async Task<IReadOnlyList<StudentAttemptSummaryDto>> GetInProgressAsync(
        long studentId, CancellationToken cancellationToken = default)
    {
        var rows = await db.ExamAttempts.AsNoTracking()
            .Where(a => a.StudentId == studentId && a.Status == "IN_PROGRESS"
                && a.Exam.Visibility == "PUBLIC" && !a.Exam.IsModeratedHidden && a.Exam.DeletedAt == null)
            .OrderByDescending(a => a.StartedAt).Take(10)
            .Select(a => new { a.Id, a.ExamId, a.Exam.Title, a.AttemptMode, a.Status,
                a.TotalQuestions, a.StartedAt, a.SubmittedAt })
            .ToListAsync(cancellationToken);
        return rows.Select(a => new StudentAttemptSummaryDto(a.Id, a.ExamId, a.Title,
            a.AttemptMode, a.Status, a.TotalQuestions, null, null, a.StartedAt, a.SubmittedAt)).ToList();
    }

    public async Task<(int CompletedCount, decimal? AverageScore)> GetDashboardSummaryAsync(
        long studentId, CancellationToken cancellationToken = default)
    {
        var completed = db.ExamAttempts.AsNoTracking()
            .Where(a => a.StudentId == studentId && a.Status == "SUBMITTED");
        var completedCount = await completed.CountAsync(cancellationToken);
        var averageValue = await completed.Where(a => a.ScorePercentage != null)
            .AverageAsync(a => (double?)a.ScorePercentage, cancellationToken);
        var average = averageValue is double value
            ? Math.Round((decimal)value, 2)
            : (decimal?)null;

        return (completedCount, average);
    }

    public Task<IReadOnlyList<StudentSubjectStatsDto>> GetSubjectStatsAsync(
        long studentId, CancellationToken cancellationToken = default)
        => GetSubjectStatsAsync(studentId, null, null, cancellationToken);

    public async Task<IReadOnlyList<StudentSubjectStatsDto>> GetSubjectStatsAsync(
        long studentId, DateTime? from, DateTime? to, CancellationToken cancellationToken = default)
    {
        var query = db.ExamAttempts.AsNoTracking()
            .Where(a => a.StudentId == studentId
                && a.AttemptMode == "ONLINE"
                && a.Status == "SUBMITTED"
                && a.ScorePercentage != null
                && a.CorrectCount != null
                && a.Exam.Folder.SubjectId != null);
        if (from.HasValue)
            query = query.Where(a => a.SubmittedAt >= from.Value);
        if (to.HasValue)
            query = query.Where(a => a.SubmittedAt < to.Value.AddDays(1));
        var rows = await query
            .GroupBy(a => new { a.Exam.Folder.SubjectId, Name = a.Exam.Folder.Subject!.Name })
            .Select(g => new
            {
                g.Key.SubjectId,
                g.Key.Name,
                Count = g.Count(),
                Correct = g.Sum(a => a.CorrectCount ?? 0),
                Total = g.Sum(a => a.TotalQuestions),
                Average = g.Average(a => (double)(a.ScorePercentage ?? 0))
            })
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(r => new StudentSubjectStatsDto(
            r.SubjectId!.Value, r.Name, r.Count, r.Correct, r.Total,
            r.Total == 0 ? 0 : Math.Round((decimal)r.Correct * 100 / r.Total, 2),
            Math.Round((decimal)r.Average, 2))).ToList();
    }
}
