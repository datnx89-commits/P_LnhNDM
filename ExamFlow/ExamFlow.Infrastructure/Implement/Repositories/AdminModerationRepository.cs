using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class AdminModerationRepository : IAdminModerationRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public AdminModerationRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(List<AdminPublicExamDto> Items, int TotalItems)> SearchPublicExamsAsync(
        AdminModerationQueryDto query,
        CancellationToken cancellationToken = default)
    {
        (int page, int pageSize) = PaginationHelper.Normalize(query.Page, query.PageSize);

        var folderMap = await LoadFolderHierarchyAsync(cancellationToken);

        IQueryable<Exam> baseQuery = _dbContext.Exams.AsNoTracking()
            .Where(e => e.Visibility == "PUBLIC" && e.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            string status = query.Status.Trim().ToUpperInvariant();
            baseQuery = status switch
            {
                "VISIBLE" => baseQuery.Where(e => !e.IsModeratedHidden),
                "HIDDEN" => baseQuery.Where(e =>
                    e.IsModeratedHidden
                    && (e.ModeratedAt == null || e.UpdatedAt <= e.ModeratedAt.Value)),
                "PENDING_REVIEW" => baseQuery.Where(e =>
                    e.IsModeratedHidden
                    && e.ModeratedAt != null
                    && e.UpdatedAt > e.ModeratedAt.Value),
                _ => baseQuery
            };
        }
        else if (query.IsModeratedHidden.HasValue)
        {
            baseQuery = baseQuery.Where(e => e.IsModeratedHidden == query.IsModeratedHidden.Value);
        }

        if (query.SubjectId.HasValue)
        {
            long subjectId = query.SubjectId.Value;
            List<long> matchingFolderIds = folderMap.Keys
                .Where(fid => ResolveFolderMetadata(fid, folderMap).SubjectId == subjectId)
                .ToList();
            baseQuery = baseQuery.Where(e => matchingFolderIds.Contains(e.FolderId));
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            string keyword = query.Q.Trim().ToLower();
            List<long> matchingSubjectFolderIds = folderMap.Keys
                .Where(fid =>
                {
                    var meta = ResolveFolderMetadata(fid, folderMap);
                    return (meta.SubjectName?.ToLower().Contains(keyword) ?? false)
                        || (meta.GradeLevelName?.ToLower().Contains(keyword) ?? false);
                })
                .ToList();

            baseQuery = baseQuery.Where(e =>
                e.Title.ToLower().Contains(keyword)
                || e.Owner.FullName.ToLower().Contains(keyword)
                || matchingSubjectFolderIds.Contains(e.FolderId));
        }

        int totalItems = await baseQuery.CountAsync(cancellationToken);

        IOrderedQueryable<Exam> ordered = (query.Sort ?? "-createdAt").Trim() switch
        {
            "createdAt" => baseQuery.OrderBy(e => e.CreatedAt).ThenBy(e => e.Id),
            "title" => baseQuery.OrderBy(e => e.Title).ThenBy(e => e.Id),
            "-title" => baseQuery.OrderByDescending(e => e.Title).ThenBy(e => e.Id),
            _ => baseQuery.OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id)
        };

        var rows = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.OwnerId,
                OwnerName = e.Owner.FullName,
                e.FolderId,
                e.MaterialType,
                e.AnswerVisibility,
                e.QuestionCount,
                e.PdfDownloadCount,
                e.OnlineAttemptCount,
                e.IsModeratedHidden,
                e.ModerationReason,
                e.ModeratedBy,
                e.ModeratedAt,
                e.UpdatedAt,
                e.CreatedAt
            })
            .ToListAsync(cancellationToken);

        List<AdminPublicExamDto> items = rows.Select(r =>
        {
            var meta = ResolveFolderMetadata(r.FolderId, folderMap);
            return new AdminPublicExamDto
            {
                Id = r.Id,
                Title = r.Title,
                LecturerId = r.OwnerId,
                LecturerName = r.OwnerName,
                SubjectId = meta.SubjectId,
                SubjectName = meta.SubjectName ?? "Chưa phân loại",
                GradeLevelId = meta.GradeLevelId,
                GradeLevelName = meta.GradeLevelName,
                MaterialType = r.MaterialType,
                AnswerVisibility = r.AnswerVisibility,
                QuestionCount = r.QuestionCount,
                PdfDownloadCount = r.PdfDownloadCount,
                OnlineAttemptCount = r.OnlineAttemptCount,
                IsModeratedHidden = r.IsModeratedHidden,
                IsPendingReview = r.IsModeratedHidden
                    && r.ModeratedAt.HasValue
                    && r.UpdatedAt > r.ModeratedAt.Value,
                ModerationReason = r.ModerationReason,
                ModeratedBy = r.ModeratedBy,
                ModeratedAt = r.ModeratedAt,
                CreatedAt = r.CreatedAt
            };
        }).ToList();

        return (items, totalItems);
    }

    public Task<Exam?> GetPublicExamForModerationAsync(long examId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Exams
            .Include(e => e.Owner)
            .FirstOrDefaultAsync(e => e.Id == examId && e.Visibility == "PUBLIC" && e.DeletedAt == null, cancellationToken);
    }

    public async Task<AdminPublicExamDto?> GetPublicExamDtoByIdAsync(long examId, CancellationToken cancellationToken = default)
    {
        var row = await _dbContext.Exams.AsNoTracking()
            .Where(e => e.Id == examId && e.Visibility == "PUBLIC" && e.DeletedAt == null)
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.OwnerId,
                OwnerName = e.Owner.FullName,
                e.FolderId,
                e.MaterialType,
                e.AnswerVisibility,
                e.QuestionCount,
                e.PdfDownloadCount,
                e.OnlineAttemptCount,
                e.IsModeratedHidden,
                e.ModerationReason,
                e.ModeratedBy,
                e.ModeratedAt,
                e.UpdatedAt,
                e.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        var folderMap = await LoadFolderHierarchyAsync(cancellationToken);
        var meta = ResolveFolderMetadata(row.FolderId, folderMap);

        return new AdminPublicExamDto
        {
            Id = row.Id,
            Title = row.Title,
            LecturerId = row.OwnerId,
            LecturerName = row.OwnerName,
            SubjectId = meta.SubjectId,
            SubjectName = meta.SubjectName ?? "Chưa phân loại",
            GradeLevelId = meta.GradeLevelId,
            GradeLevelName = meta.GradeLevelName,
            MaterialType = row.MaterialType,
            AnswerVisibility = row.AnswerVisibility,
            QuestionCount = row.QuestionCount,
            PdfDownloadCount = row.PdfDownloadCount,
            OnlineAttemptCount = row.OnlineAttemptCount,
            IsModeratedHidden = row.IsModeratedHidden,
            IsPendingReview = row.IsModeratedHidden
                && row.ModeratedAt.HasValue
                && row.UpdatedAt > row.ModeratedAt.Value,
            ModerationReason = row.ModerationReason,
            ModeratedBy = row.ModeratedBy,
            ModeratedAt = row.ModeratedAt,
            CreatedAt = row.CreatedAt
        };
    }

    public Task<AdminModerationExamReviewDto?> GetPublicExamReviewAsync(
        long examId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Exams.AsNoTracking()
            .Where(e => e.Id == examId && e.Visibility == "PUBLIC" && e.DeletedAt == null)
            .Select(e => new AdminModerationExamReviewDto
            {
                Id = e.Id,
                Title = e.Title,
                MaterialType = e.MaterialType,
                RawSourceText = e.RawSourceText,
                Visibility = e.Visibility,
                IsModeratedHidden = e.IsModeratedHidden,
                IsPendingReview = e.IsModeratedHidden
                    && e.ModeratedAt != null
                    && e.UpdatedAt > e.ModeratedAt.Value,
                ModerationReason = e.ModerationReason,
                AnswerVisibility = e.AnswerVisibility,
                HasAnswerKey = e.HasAnswerKey,
                Questions = e.ExamQuestions
                    .OrderBy(q => q.QuestionOrder)
                    .Select(q => new AdminModerationQuestionDto
                    {
                        Id = q.Id,
                        QuestionOrder = q.QuestionOrder,
                        QuestionType = q.QuestionType,
                        Content = q.Content,
                        Explanation = q.Explanation,
                        Options = q.QuestionOptions
                            .OrderBy(o => o.OptionOrder)
                            .Select(o => new AdminModerationOptionDto
                            {
                                OptionLabel = o.OptionLabel,
                                Content = o.Content,
                                IsCorrect = o.IsCorrect
                            })
                            .ToList()
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<Dictionary<long, FolderNodeInfo>> LoadFolderHierarchyAsync(CancellationToken cancellationToken)
    {
        List<FolderNodeInfo> nodes = await _dbContext.Folders.AsNoTracking()
            .Select(f => new FolderNodeInfo(
                f.Id,
                f.ParentId,
                f.SubjectId,
                f.Subject != null ? f.Subject.Name : null,
                f.GradeLevelId,
                f.GradeLevel != null ? f.GradeLevel.Name : null))
            .ToListAsync(cancellationToken);

        return nodes.ToDictionary(n => n.Id);
    }

    internal static (long? SubjectId, string? SubjectName, long? GradeLevelId, string? GradeLevelName) ResolveFolderMetadata(
        long folderId,
        IReadOnlyDictionary<long, FolderNodeInfo> folderMap)
    {
        long? subjectId = null;
        string? subjectName = null;
        long? gradeLevelId = null;
        string? gradeLevelName = null;

        long? currentId = folderId;
        int guard = 0;
        while (currentId.HasValue && guard++ < 16 && folderMap.TryGetValue(currentId.Value, out FolderNodeInfo? node))
        {
            if (!gradeLevelId.HasValue && node.GradeLevelId.HasValue)
            {
                gradeLevelId = node.GradeLevelId;
                gradeLevelName = node.GradeLevelName;
            }

            if (!subjectId.HasValue && node.SubjectId.HasValue)
            {
                subjectId = node.SubjectId;
                subjectName = node.SubjectName;
            }

            currentId = node.ParentId;
        }

        return (subjectId, subjectName, gradeLevelId, gradeLevelName);
    }

    internal sealed record FolderNodeInfo(
        long Id,
        long? ParentId,
        long? SubjectId,
        string? SubjectName,
        long? GradeLevelId,
        string? GradeLevelName);
}
