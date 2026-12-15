using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public sealed class StudentBookmarksRepository(ExamFlowDbContext db) : IStudentBookmarksRepository
{
    public Task<(IReadOnlyList<StudentExamSummaryDto> Items, int Total)> GetBookmarksAsync(
        long studentId, long? subjectId, int page, int pageSize, CancellationToken cancellationToken = default)
        => SearchBookmarksAsync(studentId, subjectId, null, page, pageSize, cancellationToken);

    public async Task<(IReadOnlyList<StudentExamSummaryDto> Items, int Total)> SearchBookmarksAsync(
        long studentId, long? subjectId, string? search, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = from bookmark in db.ExamBookmarks.AsNoTracking()
                    join exam in db.VPublicLibraryExams.AsNoTracking()
                        on bookmark.ExamId equals exam.ExamId
                    where bookmark.StudentId == studentId
                        && db.Exams.Any(e => e.Id == exam.ExamId
                            && e.Visibility == "PUBLIC"
                            && !e.IsModeratedHidden
                            && e.DeletedAt == null)
                    select new { bookmark, exam };

        if (subjectId is long id)
            query = query.Where(row => row.exam.SubjectId == id);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(row => row.exam.Title.Contains(search));

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderByDescending(row => row.bookmark.CreatedAt)
            .ThenByDescending(row => row.bookmark.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(row => row.exam)
            .ToListAsync(cancellationToken);

        var ids = rows.Select(row => row.ExamId).ToArray();
        var attemptCounts = await db.ExamAttempts.AsNoTracking()
            .Where(a => a.StudentId == studentId && ids.Contains(a.ExamId))
            .GroupBy(a => a.ExamId)
            .Select(g => new { ExamId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ExamId, x => x.Count, cancellationToken);

        var items = rows.Select(e => new StudentExamSummaryDto(
            e.ExamId, e.Title, e.MaterialType, e.DefaultPaperSize,
            e.AnswerVisibility, e.HasAnswerKey, e.QuestionCount,
            e.SubjectId, e.SubjectName, e.GradeLevelId, e.GradeLevelName,
            e.LecturerId, e.LecturerName, true,
            attemptCounts.GetValueOrDefault(e.ExamId), e.UpdatedAt)).ToList();

        return (items, total);
    }

    public Task<bool> IsPublicExamAvailableAsync(long examId, CancellationToken cancellationToken = default) =>
        db.VPublicLibraryExams.AsNoTracking()
            .AnyAsync(e => e.ExamId == examId
                && db.Exams.Any(exam => exam.Id == e.ExamId
                    && exam.Visibility == "PUBLIC"
                    && !exam.IsModeratedHidden
                    && exam.DeletedAt == null), cancellationToken);

    public Task<bool> ExistsAsync(long studentId, long examId, CancellationToken cancellationToken = default) =>
        db.ExamBookmarks.AsNoTracking()
            .AnyAsync(b => b.StudentId == studentId && b.ExamId == examId, cancellationToken);

    public async Task<bool> TryAddIgnoreDuplicateAsync(ExamBookmark bookmark, CancellationToken cancellationToken = default)
    {
        db.ExamBookmarks.Add(bookmark);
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

    public Task DeleteAsync(long studentId, long examId, CancellationToken cancellationToken = default) =>
        db.ExamBookmarks
            .Where(b => b.StudentId == studentId && b.ExamId == examId)
            .ExecuteDeleteAsync(cancellationToken);

    private static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 }
        || (ex.InnerException?.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase) ?? false);
}
