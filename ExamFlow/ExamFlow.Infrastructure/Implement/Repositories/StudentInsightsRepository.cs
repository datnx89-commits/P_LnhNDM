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
        {
            var subjects = await GetFolderSubjectsAsync(studentId, cancellationToken);
            var folderIds = subjects.Where(s => s.SubjectId == id).Select(s => s.FolderId).ToArray();
            if (folderIds.Length == 0) return ([], 0);
            query = query.Where(a => folderIds.Contains(a.Exam.FolderId));
        }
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
                && a.CorrectCount != null);
        if (from.HasValue)
            query = query.Where(a => a.SubmittedAt >= from.Value);
        if (to.HasValue)
            query = query.Where(a => a.SubmittedAt < to.Value.AddDays(1));
        var rows = await query
            .GroupBy(a => a.Exam.FolderId)
            .Select(g => new
            {
                FolderId = g.Key,
                Count = g.Count(),
                Correct = g.Sum(a => a.CorrectCount ?? 0),
                Total = g.Sum(a => a.TotalQuestions),
                ScoreSum = g.Sum(a => (double)(a.ScorePercentage ?? 0))
            })
            .ToListAsync(cancellationToken);

        if (rows.Count == 0) return [];
        var subjects = await GetFolderSubjectsAsync(studentId, cancellationToken);
        return rows.Join(subjects, r => r.FolderId, s => s.FolderId, (r, s) => new { r, s })
            .GroupBy(x => new { x.s.SubjectId, x.s.Name }, x => x.r)
            .OrderBy(g => g.Key.Name)
            .Select(g =>
            {
                var count = g.Sum(r => r.Count);
                var correct = g.Sum(r => r.Correct);
                var total = g.Sum(r => r.Total);
                return new StudentSubjectStatsDto(g.Key.SubjectId, g.Key.Name, count, correct, total,
                    total == 0 ? 0 : Math.Round((decimal)correct * 100 / total, 2),
                    Math.Round((decimal)g.Sum(r => r.ScoreSum) / count, 2));
            }).ToList();
    }

    private sealed record FolderSubject(long FolderId, long SubjectId, string Name);

    // Only the root stores the subject. Level 3 can contain further subfolders.
    private Task<List<FolderSubject>> GetFolderSubjectsAsync(long studentId, CancellationToken cancellationToken) =>
        db.Database.SqlQuery<FolderSubject>($"""
            WITH paths AS (
                SELECT DISTINCT f.id AS FolderId, f.parent_id, f.subject_id
                FROM exam_attempts a
                JOIN exams e ON e.id = a.exam_id
                JOIN folders f ON f.id = e.folder_id
                WHERE a.student_id = {studentId}
                UNION ALL
                SELECT child.FolderId, parent.parent_id, parent.subject_id
                FROM paths child
                JOIN folders parent ON parent.id = child.parent_id
                WHERE child.subject_id IS NULL
            )
            SELECT p.FolderId, s.id AS SubjectId, s.name AS Name
            FROM paths p JOIN subjects s ON s.id = p.subject_id
            """).ToListAsync(cancellationToken);
}
