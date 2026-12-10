using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class StudentLibraryRepository : IStudentLibraryRepository
{
    private const string PublicVisibility = "PUBLIC";

    private readonly ExamFlowDbContext _context;

    public StudentLibraryRepository(ExamFlowDbContext context)
    {
        _context = context;
    }

    public async Task<(List<Exam> Items, int TotalCount)> SearchPublicExamsAsync(
        StudentLibraryExamFilterRequestDto filter,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Exams
            .AsNoTracking()
            .Include(e => e.Owner)
            .Include(e => e.Folder)
                .ThenInclude(f => f.Subject)
            .Include(e => e.Folder)
                .ThenInclude(f => f.GradeLevel)
            .Where(e => e.Visibility == PublicVisibility && !e.IsModeratedHidden && e.DeletedAt == null);

        if (filter.SubjectId.HasValue)
        {
            query = query.Where(e => e.Folder.SubjectId == filter.SubjectId.Value);
        }

        if (filter.GradeLevelId.HasValue)
        {
            query = query.Where(e => e.Folder.GradeLevelId == filter.GradeLevelId.Value);
        }

        if (filter.HasAnswerKey.HasValue)
        {
            query = query.Where(e => e.HasAnswerKey == filter.HasAnswerKey.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var q = filter.Q.Trim();
            query = query.Where(e => e.Title.Contains(q) ||
                                     (e.Folder.Subject != null && e.Folder.Subject.Name.Contains(q)));
        }

        if (!string.IsNullOrWhiteSpace(filter.LecturerName))
        {
            var lecturer = filter.LecturerName.Trim();
            query = query.Where(e => e.Owner.FullName.Contains(lecturer));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        query = ApplySortWhitelist(query, filter.Sort);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<Exam?> GetPublicExamDetailAsync(long examId, CancellationToken cancellationToken = default)
    {
        return await _context.Exams
            .AsNoTracking()
            .Include(e => e.Owner)
            .Include(e => e.Folder)
                .ThenInclude(f => f.Subject)
            .Include(e => e.Folder)
                .ThenInclude(f => f.GradeLevel)
            .Include(e => e.ExamQuestions.OrderBy(q => q.QuestionOrder))
                .ThenInclude(q => q.QuestionOptions.OrderBy(o => o.OptionOrder))
            .FirstOrDefaultAsync(
                e => e.Id == examId && e.Visibility == PublicVisibility && !e.IsModeratedHidden && e.DeletedAt == null,
                cancellationToken);
    }

    public async Task<int> CountStudentAttemptsAsync(long studentId, long examId, CancellationToken cancellationToken = default)
    {
        if (studentId <= 0)
        {
            return 0;
        }

        return await _context.ExamAttempts
            .AsNoTracking()
            .CountAsync(a => a.StudentId == studentId && a.ExamId == examId && a.Status == "SUBMITTED", cancellationToken);
    }

    public async Task<(List<ExamCollection> Items, int TotalCount)> SearchPublicCollectionsAsync(
        StudentCollectionFilterRequestDto filter,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ExamCollections
            .AsNoTracking()
            .Include(c => c.Owner)
            .Include(c => c.Subject)
            .Include(c => c.GradeLevel)
            .Include(c => c.ExamCollectionItems)
                .ThenInclude(i => i.Exam)
            .Where(c => c.Visibility == PublicVisibility && c.DeletedAt == null);

        if (filter.SubjectId.HasValue)
        {
            query = query.Where(c => c.SubjectId == filter.SubjectId.Value);
        }

        if (filter.GradeLevelId.HasValue)
        {
            query = query.Where(c => c.GradeLevelId == filter.GradeLevelId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var q = filter.Q.Trim();
            query = query.Where(c => c.Title.Contains(q) || (c.Description != null && c.Description.Contains(q)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var items = await query
            .OrderByDescending(c => c.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<ExamCollection?> GetPublicCollectionDetailAsync(
        long collectionId,
        CancellationToken cancellationToken = default)
    {
        return await _context.ExamCollections
            .AsNoTracking()
            .Include(c => c.Owner)
            .Include(c => c.Subject)
            .Include(c => c.GradeLevel)
            .Include(c => c.ExamCollectionItems.OrderBy(i => i.ItemOrder))
                .ThenInclude(i => i.Exam)
                    .ThenInclude(e => e.Owner)
            .Include(c => c.ExamCollectionItems)
                .ThenInclude(i => i.Exam)
                    .ThenInclude(e => e.Folder)
                        .ThenInclude(f => f.Subject)
            .Include(c => c.ExamCollectionItems)
                .ThenInclude(i => i.Exam)
                    .ThenInclude(e => e.Folder)
                        .ThenInclude(f => f.GradeLevel)
            .FirstOrDefaultAsync(c => c.Id == collectionId && c.Visibility == PublicVisibility && c.DeletedAt == null, cancellationToken);
    }

    public async Task<bool> IsExamPublicAsync(long examId, CancellationToken cancellationToken = default)
    {
        return await _context.Exams
            .AsNoTracking()
            .AnyAsync(e => e.Id == examId && e.Visibility == PublicVisibility && !e.IsModeratedHidden && e.DeletedAt == null, cancellationToken);
    }

    private static IQueryable<Exam> ApplySortWhitelist(IQueryable<Exam> query, string? sort)
    {
        return sort?.Trim() switch
        {
            "createdAt" => query.OrderBy(e => e.CreatedAt),
            "-updatedAt" => query.OrderByDescending(e => e.UpdatedAt),
            "updatedAt" => query.OrderBy(e => e.UpdatedAt),
            "title" => query.OrderBy(e => e.Title),
            "-title" => query.OrderByDescending(e => e.Title),
            "-onlineAttemptCount" => query.OrderByDescending(e => e.OnlineAttemptCount),
            _ => query.OrderByDescending(e => e.CreatedAt)
        };
    }
}
