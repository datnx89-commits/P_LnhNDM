using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class StudentBookmarkRepository : IStudentBookmarkRepository
{
    private const string PublicVisibility = "PUBLIC";

    private readonly ExamFlowDbContext _context;

    public StudentBookmarkRepository(ExamFlowDbContext context)
    {
        _context = context;
    }

    public async Task<HashSet<long>> GetBookmarkedExamIdsAsync(
        long studentId,
        IEnumerable<long> examIds,
        CancellationToken cancellationToken = default)
    {
        if (studentId <= 0)
        {
            return new HashSet<long>();
        }

        var idList = examIds.Distinct().ToList();
        if (idList.Count == 0)
        {
            return new HashSet<long>();
        }

        var ids = await _context.ExamBookmarks
            .AsNoTracking()
            .Where(b => b.StudentId == studentId && idList.Contains(b.ExamId))
            .Select(b => b.ExamId)
            .ToListAsync(cancellationToken);

        return ids.ToHashSet();
    }

    public async Task<(List<Exam> Items, int TotalCount)> GetBookmarkedExamsAsync(
        long studentId,
        long? subjectId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ExamBookmarks
            .AsNoTracking()
            .Where(b => b.StudentId == studentId &&
                        b.Exam.Visibility == PublicVisibility &&
                        !b.Exam.IsModeratedHidden &&
                        b.Exam.DeletedAt == null);

        if (subjectId.HasValue)
        {
            query = query.Where(b => b.Exam.Folder.SubjectId == subjectId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 100);

        var items = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .Select(b => b.Exam)
            .Include(e => e.Owner)
            .Include(e => e.Folder)
                .ThenInclude(f => f.Subject)
            .Include(e => e.Folder)
                .ThenInclude(f => f.GradeLevel)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> ExistsAsync(long studentId, long examId, CancellationToken cancellationToken = default)
    {
        if (studentId <= 0)
        {
            return false;
        }

        return await _context.ExamBookmarks
            .AsNoTracking()
            .AnyAsync(b => b.StudentId == studentId && b.ExamId == examId, cancellationToken);
    }

    public async Task AddAsync(ExamBookmark bookmark, CancellationToken cancellationToken = default)
    {
        _context.ExamBookmarks.Add(bookmark);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RemoveAsync(long studentId, long examId, CancellationToken cancellationToken = default)
    {
        var existing = await _context.ExamBookmarks
            .FirstOrDefaultAsync(b => b.StudentId == studentId && b.ExamId == examId, cancellationToken);

        if (existing is null)
        {
            return false;
        }

        _context.ExamBookmarks.Remove(existing);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
