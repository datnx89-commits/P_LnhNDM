using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class StudentExamRepository : IStudentExamRepository
{
    private const string PublicVisibility = "PUBLIC";
    private const string PendingStatus = "PENDING";

    private readonly ExamFlowDbContext _context;

    public StudentExamRepository(ExamFlowDbContext context)
    {
        _context = context;
    }

    public async Task<List<GradeLevel>> GetActiveGradeLevelsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.GradeLevels
            .AsNoTracking()
            .Where(g => !g.IsHidden)
            .OrderBy(g => g.SortOrder)
            .ThenBy(g => g.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Folder>> GetPublicFoldersAsync(long? subjectId, long? gradeLevelId, CancellationToken cancellationToken = default)
    {
        var query = _context.Folders
            .AsNoTracking()
            .Include(f => f.Parent)
                .ThenInclude(p => p!.Parent)
            .Where(f => f.DeletedAt == null &&
                        (f.Parent == null || f.Parent.DeletedAt == null) &&
                        (f.Parent == null || f.Parent.Parent == null || f.Parent.Parent.DeletedAt == null) &&
                        (f.Subject == null || !f.Subject.IsHidden) &&
                        (f.Parent == null || f.Parent.Subject == null || !f.Parent.Subject.IsHidden) &&
                        (f.Parent == null || f.Parent.Parent == null || f.Parent.Parent.Subject == null || !f.Parent.Parent.Subject.IsHidden) &&
                        (f.GradeLevel == null || !f.GradeLevel.IsHidden) &&
                        (f.Parent == null || f.Parent.GradeLevel == null || !f.Parent.GradeLevel.IsHidden) &&
                        (f.Parent == null || f.Parent.Parent == null || f.Parent.Parent.GradeLevel == null || !f.Parent.Parent.GradeLevel.IsHidden) &&
                        f.Exams.Any(e => e.Visibility == PublicVisibility && !e.IsModeratedHidden && e.DeletedAt == null));

        if (subjectId.HasValue)
        {
            var sid = subjectId.Value;
            query = query.Where(f =>
                f.SubjectId == sid ||
                (f.Parent != null && f.Parent.SubjectId == sid) ||
                (f.Parent != null && f.Parent.Parent != null && f.Parent.Parent.SubjectId == sid));
        }

        if (gradeLevelId.HasValue)
        {
            var gid = gradeLevelId.Value;
            query = query.Where(f =>
                f.GradeLevelId == gid ||
                (f.Parent != null && f.Parent.GradeLevelId == gid) ||
                (f.Parent != null && f.Parent.Parent != null && f.Parent.Parent.GradeLevelId == gid));
        }

        return await query
            .OrderBy(f => f.SortOrder)
            .ThenBy(f => f.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<Exam> Items, int TotalCount)> SearchPublicExamsAsync(
        PublicExamFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var query = IncludeExamFolderHierarchy(BasePublicExamsQuery().Include(e => e.Owner));

        if (filter.SubjectId.HasValue)
        {
            var sid = filter.SubjectId.Value;
            query = query.Where(e =>
                e.Folder.SubjectId == sid ||
                (e.Folder.Parent != null && e.Folder.Parent.SubjectId == sid) ||
                (e.Folder.Parent != null && e.Folder.Parent.Parent != null && e.Folder.Parent.Parent.SubjectId == sid));
        }

        if (filter.GradeLevelId.HasValue)
        {
            var gid = filter.GradeLevelId.Value;
            query = query.Where(e =>
                e.Folder.GradeLevelId == gid ||
                (e.Folder.Parent != null && e.Folder.Parent.GradeLevelId == gid) ||
                (e.Folder.Parent != null && e.Folder.Parent.Parent != null && e.Folder.Parent.Parent.GradeLevelId == gid));
        }

        if (filter.FolderId.HasValue)
        {
            var fid = filter.FolderId.Value;
            query = query.Where(e =>
                e.FolderId == fid ||
                e.Folder.ParentId == fid ||
                (e.Folder.Parent != null && e.Folder.Parent.ParentId == fid));
        }

        if (!string.IsNullOrWhiteSpace(filter.AnswerVisibility))
        {
            var answerVisibility = filter.AnswerVisibility.Trim().ToUpperInvariant();
            if (answerVisibility == "WITH_ANSWERS")
            {
                query = query.Where(e => e.AnswerVisibility == "WITH_ANSWERS" && e.HasAnswerKey);
            }
            else if (answerVisibility == "NONE")
            {
                query = query.Where(e => e.AnswerVisibility == "NONE" || !e.HasAnswerKey);
            }
        }

        if (!string.IsNullOrWhiteSpace(filter.MaterialType))
        {
            var materialType = filter.MaterialType.Trim().ToUpperInvariant();
            query = query.Where(e => e.MaterialType == materialType);
        }

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var keyword = filter.Keyword.Trim();
            query = query.Where(e =>
                e.Title.Contains(keyword) ||
                e.Owner.FullName.Contains(keyword) ||
                (e.Folder.Subject != null && e.Folder.Subject.Name.Contains(keyword)) ||
                (e.Folder.Parent != null && e.Folder.Parent.Subject != null && e.Folder.Parent.Subject.Name.Contains(keyword)) ||
                (e.Folder.Parent != null && e.Folder.Parent.Parent != null && e.Folder.Parent.Parent.Subject != null && e.Folder.Parent.Parent.Subject.Name.Contains(keyword)));
        }

        if (!string.IsNullOrWhiteSpace(filter.LecturerName))
        {
            var lecturer = filter.LecturerName.Trim();
            query = query.Where(e => e.Owner.FullName.Contains(lecturer));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var sortedQuery = (filter.SortBy ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "attempts" or "popular" => query.OrderByDescending(e => e.OnlineAttemptCount).ThenByDescending(e => e.UpdatedAt),
            "downloads" => query.OrderByDescending(e => e.PdfDownloadCount).ThenByDescending(e => e.UpdatedAt),
            _ => query.OrderByDescending(e => e.UpdatedAt)
        };

        var items = await sortedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<Exam?> GetPublicExamDetailAsync(long examId, CancellationToken cancellationToken = default)
    {
        return await IncludeExamFolderHierarchy(BasePublicExamsQuery().Include(e => e.Owner))
            .Include(e => e.ExamQuestions.OrderBy(q => q.QuestionOrder))
                .ThenInclude(q => q.QuestionOptions.OrderBy(o => o.OptionOrder))
            .FirstOrDefaultAsync(e => e.Id == examId, cancellationToken);
    }

    public async Task<HashSet<long>> GetBookmarkedExamIdsAsync(
        long studentId,
        IEnumerable<long> examIds,
        CancellationToken cancellationToken = default)
    {
        var idList = examIds.Distinct().ToList();
        if (idList.Count == 0 || studentId <= 0)
        {
            return new HashSet<long>();
        }

        var bookmarked = await _context.ExamBookmarks
            .AsNoTracking()
            .Where(b => b.StudentId == studentId && idList.Contains(b.ExamId))
            .Select(b => b.ExamId)
            .ToListAsync(cancellationToken);

        return bookmarked.ToHashSet();
    }

    public async Task<List<Exam>> GetBookmarkedExamsAsync(long studentId, CancellationToken cancellationToken = default)
    {
        var bookmarkedExamQuery =
            from b in _context.ExamBookmarks.AsNoTracking()
            join e in BasePublicExamsQuery() on b.ExamId equals e.Id
            where b.StudentId == studentId
            orderby b.CreatedAt descending
            select e;

        return await IncludeExamFolderHierarchy(bookmarkedExamQuery.Include(e => e.Owner))
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetBookmarkedExamCountAsync(long studentId, CancellationToken cancellationToken = default)
    {
        if (studentId <= 0)
        {
            return 0;
        }

        return await (
            from b in _context.ExamBookmarks.AsNoTracking()
            join e in BasePublicExamsQuery() on b.ExamId equals e.Id
            where b.StudentId == studentId
            select b.Id
        ).CountAsync(cancellationToken);
    }

    public async Task<bool> IsExamPublicAsync(long examId, CancellationToken cancellationToken = default)
    {
        return await BasePublicExamsQuery().AnyAsync(e => e.Id == examId, cancellationToken);
    }

    public async Task<bool> BookmarkExistsAsync(long studentId, long examId, CancellationToken cancellationToken = default)
    {
        if (studentId <= 0)
        {
            return false;
        }

        return await _context.ExamBookmarks
            .AsNoTracking()
            .AnyAsync(b => b.StudentId == studentId && b.ExamId == examId, cancellationToken);
    }

    public async Task AddBookmarkAsync(ExamBookmark bookmark, CancellationToken cancellationToken = default)
    {
        _context.ExamBookmarks.Add(bookmark);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RemoveBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default)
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

    public async Task<bool> HasPendingErrorReportAsync(
        long reporterId,
        long examId,
        long? questionId,
        CancellationToken cancellationToken = default)
    {
        return await _context.ExamErrorReports
            .AsNoTracking()
            .AnyAsync(r => r.ReporterId == reporterId &&
                           r.ExamId == examId &&
                           r.QuestionId == questionId &&
                           r.Status == PendingStatus,
                cancellationToken);
    }

    public async Task<bool> QuestionBelongsToExamAsync(long examId, long questionId, CancellationToken cancellationToken = default)
    {
        return await _context.ExamQuestions
            .AsNoTracking()
            .AnyAsync(q => q.Id == questionId && q.ExamId == examId, cancellationToken);
    }

    public async Task AddErrorReportAsync(
        ExamErrorReport report,
        Notification? lecturerNotification,
        CancellationToken cancellationToken = default)
    {
        _context.ExamErrorReports.Add(report);
        if (lecturerNotification is not null)
        {
            _context.Notifications.Add(lecturerNotification);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<Exam> BasePublicExamsQuery()
    {
        // BR-11: Only PUBLIC, non-moderated-hidden, non-deleted exams in active folder hierarchy (Subject -> Grade -> Subfolder).
        return _context.Exams
            .AsNoTracking()
            .Where(e => e.Visibility == PublicVisibility &&
                        !e.IsModeratedHidden &&
                        e.DeletedAt == null &&
                        e.Folder.DeletedAt == null &&
                        (e.Folder.Parent == null || e.Folder.Parent.DeletedAt == null) &&
                        (e.Folder.Parent == null || e.Folder.Parent.Parent == null || e.Folder.Parent.Parent.DeletedAt == null) &&
                        (e.Folder.Subject == null || !e.Folder.Subject.IsHidden) &&
                        (e.Folder.Parent == null || e.Folder.Parent.Subject == null || !e.Folder.Parent.Subject.IsHidden) &&
                        (e.Folder.Parent == null || e.Folder.Parent.Parent == null || e.Folder.Parent.Parent.Subject == null || !e.Folder.Parent.Parent.Subject.IsHidden) &&
                        (e.Folder.GradeLevel == null || !e.Folder.GradeLevel.IsHidden) &&
                        (e.Folder.Parent == null || e.Folder.Parent.GradeLevel == null || !e.Folder.Parent.GradeLevel.IsHidden) &&
                        (e.Folder.Parent == null || e.Folder.Parent.Parent == null || e.Folder.Parent.Parent.GradeLevel == null || !e.Folder.Parent.Parent.GradeLevel.IsHidden));
    }

    private static IQueryable<Exam> IncludeExamFolderHierarchy(IQueryable<Exam> query)
    {
        return query
            .Include(e => e.Folder)
                .ThenInclude(f => f.Subject)
            .Include(e => e.Folder)
                .ThenInclude(f => f.GradeLevel)
            .Include(e => e.Folder)
                .ThenInclude(f => f.Parent)
                    .ThenInclude(p => p!.Subject)
            .Include(e => e.Folder)
                .ThenInclude(f => f.Parent)
                    .ThenInclude(p => p!.GradeLevel)
            .Include(e => e.Folder)
                .ThenInclude(f => f.Parent)
                    .ThenInclude(p => p!.Parent)
                        .ThenInclude(gp => gp!.Subject)
            .Include(e => e.Folder)
                .ThenInclude(f => f.Parent)
                    .ThenInclude(p => p!.Parent)
                        .ThenInclude(gp => gp!.GradeLevel);
    }
}
