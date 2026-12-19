using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class LecturerExamService : ILecturerExamService
{
    private readonly ILecturerExamRepository _examRepository;
    private readonly IFolderRepository _folderRepository;
    private readonly INotificationRepository? _notificationRepository;

    public LecturerExamService(
        ILecturerExamRepository examRepository,
        IFolderRepository folderRepository,
        INotificationRepository? notificationRepository = null)
    {
        _examRepository = examRepository;
        _folderRepository = folderRepository;
        _notificationRepository = notificationRepository;
    }

    public async Task<PagedResultDto<LecturerExamSummaryDto>> GetMyExamsAsync(
        long lecturerId,
        long? folderId,
        string? visibility,
        string? q,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        int safePage = page < 1 ? 1 : page;
        int safePageSize = pageSize < 1 ? 20 : Math.Min(pageSize, 100);

        List<Folder> folders = await _folderRepository.GetActiveByOwnerAsync(lecturerId, cancellationToken);
        Dictionary<long, Folder> folderMap = folders.ToDictionary(f => f.Id);

        List<Exam> exams = await _examRepository.GetActiveByOwnerAsync(lecturerId, cancellationToken);

        if (folderId.HasValue)
        {
            HashSet<long> allowedFolderIds = CollectSubtreeIds(folderId.Value, folders);
            exams = exams.Where(e => allowedFolderIds.Contains(e.FolderId)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(visibility))
        {
            string vis = visibility.Trim().ToUpperInvariant();
            exams = exams.Where(e => e.Visibility == vis).ToList();
        }

        List<LecturerExamSummaryDto> summaries = exams
            .Select(e => MapToSummary(e, folderMap))
            .ToList();

        if (!string.IsNullOrWhiteSpace(q))
        {
            string keyword = q.Trim().ToLowerInvariant();
            summaries = summaries
                .Where(x =>
                    x.Title.ToLowerInvariant().Contains(keyword) ||
                    x.FolderPath.ToLowerInvariant().Contains(keyword) ||
                    x.SubjectName.ToLowerInvariant().Contains(keyword))
                .ToList();
        }

        int totalItems = summaries.Count;
        int totalPages = totalItems == 0 ? 0 : (int)Math.Ceiling(totalItems / (double)safePageSize);

        return new PagedResultDto<LecturerExamSummaryDto>
        {
            Items = summaries.Skip((safePage - 1) * safePageSize).Take(safePageSize).ToList(),
            Pagination = new PaginationDto
            {
                Page = safePage,
                PageSize = safePageSize,
                TotalItems = totalItems,
                TotalPages = totalPages
            }
        };
    }

    public async Task<LecturerExamDetailDto> GetDetailAsync(long lecturerId, long examId, CancellationToken cancellationToken = default)
    {
        Exam exam = await _examRepository.GetByIdForOwnerAsync(examId, lecturerId, includeQuestions: true, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");

        // Tự sinh ShareSlug nếu đề đã PUBLIC nhưng chưa có slug (vd: công khai hàng loạt/thư mục trước đây).
        if (exam.Visibility == "PUBLIC" && string.IsNullOrWhiteSpace(exam.ShareSlug))
        {
            exam.ShareSlug = $"exam-{exam.Id}-{Guid.NewGuid().ToString("N")[..6]}";
            exam.QrEnabledOnPrint = true;
            await _examRepository.SaveChangesAsync(cancellationToken);
        }

        List<Folder> folders = await _folderRepository.GetActiveByOwnerAsync(lecturerId, cancellationToken);
        Dictionary<long, Folder> folderMap = folders.ToDictionary(f => f.Id);

        return new LecturerExamDetailDto
        {
            Id = exam.Id,
            FolderId = exam.FolderId,
            FolderPath = BuildFolderPath(exam.FolderId, folderMap),
            Title = exam.Title,
            MaterialType = exam.MaterialType,
            RawSourceText = exam.RawSourceText,
            DefaultPaperSize = exam.DefaultPaperSize,
            HeaderTemplateId = exam.HeaderTemplateId,
            PrintLayoutPresetId = exam.PrintLayoutPresetId,
            Visibility = exam.Visibility,
            AnswerVisibility = exam.AnswerVisibility,
            HasAnswerKey = exam.HasAnswerKey,
            IsModeratedHidden = exam.IsModeratedHidden,
            ModerationReason = exam.ModerationReason,
            QuestionCount = exam.QuestionCount,
            ShareSlug = exam.ShareSlug,
            PdfDownloadCount = exam.PdfDownloadCount,
            OnlineAttemptCount = exam.OnlineAttemptCount,
            UpdatedAt = exam.UpdatedAt,
            Questions = exam.ExamQuestions
                .OrderBy(q => q.QuestionOrder)
                .Select(q => new LecturerExamQuestionDto
                {
                    Id = q.Id,
                    QuestionOrder = q.QuestionOrder,
                    QuestionType = q.QuestionType,
                    Content = q.Content,
                    Explanation = q.Explanation,
                    Options = q.QuestionOptions
                        .OrderBy(o => o.OptionOrder)
                        .Select(o => new LecturerQuestionOptionDto
                        {
                            Id = o.Id,
                            OptionOrder = o.OptionOrder,
                            OptionLabel = o.OptionLabel,
                            Content = o.Content,
                            IsCorrect = o.IsCorrect
                        })
                        .ToList()
                })
                .ToList()
        };
    }

    public async Task MoveAsync(long lecturerId, long examId, MoveExamRequestDto request, CancellationToken cancellationToken = default)
    {
        Exam exam = await _examRepository.GetByIdForOwnerAsync(examId, lecturerId, false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");

        Folder targetFolder = await _folderRepository.GetByIdForOwnerAsync(request.TargetFolderId, lecturerId, false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy thư mục đích.");

        if (exam.FolderId != targetFolder.Id)
        {
            await EnsureUniqueTitlesInFolderAsync(lecturerId, targetFolder, new[] { exam }, cancellationToken);
        }

        exam.FolderId = targetFolder.Id;
        exam.UpdatedAt = DateTime.UtcNow;
        await _examRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateVisibilityAsync(
        long lecturerId,
        long examId,
        UpdateVisibilityRequestDto request,
        CancellationToken cancellationToken = default)
    {
        string visibility = (request.Visibility ?? string.Empty).Trim().ToUpperInvariant();
        if (visibility != "PRIVATE" && visibility != "PUBLIC")
        {
            throw new AppException(400, "Trạng thái hiển thị chỉ được là PRIVATE hoặc PUBLIC.");
        }

        string answerVisibility = visibility == "PRIVATE"
            ? "NONE"
            : (request.AnswerVisibility ?? "NONE").Trim().ToUpperInvariant();

        if (answerVisibility != "NONE" && answerVisibility != "WITH_ANSWERS")
        {
            throw new AppException(400, "Chế độ đáp án chỉ được là NONE hoặc WITH_ANSWERS.");
        }

        Exam exam = await _examRepository.GetByIdForOwnerAsync(examId, lecturerId, false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");

        if (answerVisibility == "WITH_ANSWERS" && !exam.HasAnswerKey)
        {
            throw new AppException(400, "Đề thi này chưa có đáp án nên không thể bật chế độ công khai kèm đáp án.");
        }

        exam.Visibility = visibility;
        exam.AnswerVisibility = answerVisibility;
        exam.UpdatedAt = DateTime.UtcNow;
        await _examRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<LecturerExamSummaryDto> CloneAsync(
        long lecturerId,
        long examId,
        CloneExamRequestDto? request,
        CancellationToken cancellationToken = default)
    {
        Exam source = await _examRepository.GetByIdForOwnerAsync(examId, lecturerId, includeQuestions: true, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra gốc.");

        long targetFolderId = request?.TargetFolderId ?? source.FolderId;
        Folder targetFolder = await _folderRepository.GetByIdForOwnerAsync(targetFolderId, lecturerId, false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy thư mục đích.");

        string newTitle = string.IsNullOrWhiteSpace(request?.Title)
            ? $"{source.Title} (Bản sao)"
            : request!.Title!.Trim();

        await EnsureUniqueTitlesInFolderAsync(
            lecturerId,
            targetFolder,
            new[] { new Exam { Id = 0, Title = newTitle } },
            cancellationToken);

        // BR-10: Bản sao độc lập hoàn toàn (mặc định PRIVATE, không ảnh hưởng bản gốc).
        DateTime nowUtc = DateTime.UtcNow;
        var clone = new Exam
        {
            OwnerId = lecturerId,
            FolderId = targetFolder.Id,
            ClonedFromExamId = source.Id,
            HeaderTemplateId = source.HeaderTemplateId,
            PrintLayoutPresetId = source.PrintLayoutPresetId,
            Title = newTitle,
            MaterialType = source.MaterialType,
            RawSourceText = source.RawSourceText,
            SourceFileType = source.SourceFileType,
            DefaultPaperSize = source.DefaultPaperSize,
            Visibility = "PRIVATE",
            AnswerVisibility = "NONE",
            HasAnswerKey = source.HasAnswerKey,
            QuestionCount = source.QuestionCount,
            QrEnabledOnPrint = source.QrEnabledOnPrint,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        };

        foreach (ExamQuestion q in source.ExamQuestions.OrderBy(x => x.QuestionOrder))
        {
            var clonedQuestion = new ExamQuestion
            {
                QuestionOrder = q.QuestionOrder,
                QuestionType = q.QuestionType,
                Content = q.Content,
                Explanation = q.Explanation,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            };

            foreach (QuestionOption opt in q.QuestionOptions.OrderBy(o => o.OptionOrder))
            {
                clonedQuestion.QuestionOptions.Add(new QuestionOption
                {
                    OptionOrder = opt.OptionOrder,
                    OptionLabel = opt.OptionLabel,
                    Content = opt.Content,
                    IsCorrect = opt.IsCorrect
                });
            }

            clone.ExamQuestions.Add(clonedQuestion);
        }

        await _examRepository.AddAsync(clone, cancellationToken);
        await _examRepository.SaveChangesAsync(cancellationToken);

        List<Folder> folders = await _folderRepository.GetActiveByOwnerAsync(lecturerId, cancellationToken);
        return MapToSummary(clone, folders.ToDictionary(f => f.Id));
    }

    public async Task SoftDeleteAsync(long lecturerId, long examId, CancellationToken cancellationToken = default)
    {
        Exam exam = await _examRepository.GetByIdForOwnerAsync(examId, lecturerId, false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");

        // BR-09: Xóa mềm đưa vào Thùng rác (lưu 30 ngày).
        DateTime nowUtc = DateTime.UtcNow;
        exam.DeletedAt = nowUtc;
        exam.UpdatedAt = nowUtc;
        await _examRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<BulkActionResultDto> BulkMoveAsync(
        long lecturerId,
        BulkMoveExamsRequestDto request,
        CancellationToken cancellationToken = default)
    {
        List<long> examIds = NormalizeExamIds(request.ExamIds);

        Folder targetFolder = await _folderRepository.GetByIdForOwnerAsync(request.TargetFolderId, lecturerId, false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy thư mục đích.");

        List<Exam> exams = await _examRepository.GetByIdsForOwnerAsync(examIds, lecturerId, cancellationToken);
        if (exams.Count == 0)
        {
            throw new AppException(404, "Không tìm thấy bài kiểm tra nào hợp lệ để di chuyển.");
        }

        await EnsureUniqueTitlesInFolderAsync(lecturerId, targetFolder, exams, cancellationToken);

        DateTime nowUtc = DateTime.UtcNow;
        foreach (Exam exam in exams)
        {
            exam.FolderId = targetFolder.Id;
            exam.UpdatedAt = nowUtc;
        }

        await _examRepository.SaveChangesAsync(cancellationToken);
        return new BulkActionResultDto { AffectedCount = exams.Count };
    }

    public async Task<BulkActionResultDto> BulkUpdateVisibilityAsync(
        long lecturerId,
        BulkVisibilityExamsRequestDto request,
        CancellationToken cancellationToken = default)
    {
        List<long> examIds = NormalizeExamIds(request.ExamIds);

        string visibility = (request.Visibility ?? string.Empty).Trim().ToUpperInvariant();
        if (visibility != "PRIVATE" && visibility != "PUBLIC")
        {
            throw new AppException(400, "Trạng thái hiển thị chỉ được là PRIVATE hoặc PUBLIC.");
        }

        string answerVisibility = visibility == "PRIVATE"
            ? "NONE"
            : (request.AnswerVisibility ?? "NONE").Trim().ToUpperInvariant();

        if (answerVisibility != "NONE" && answerVisibility != "WITH_ANSWERS")
        {
            throw new AppException(400, "Chế độ đáp án chỉ được là NONE hoặc WITH_ANSWERS.");
        }

        List<Exam> exams = await _examRepository.GetByIdsForOwnerAsync(examIds, lecturerId, cancellationToken);
        if (exams.Count == 0)
        {
            throw new AppException(404, "Không tìm thấy bài kiểm tra nào hợp lệ để cập nhật.");
        }

        DateTime nowUtc = DateTime.UtcNow;
        foreach (Exam exam in exams)
        {
            exam.Visibility = visibility;
            exam.AnswerVisibility = answerVisibility == "WITH_ANSWERS" && exam.HasAnswerKey ? "WITH_ANSWERS" : "NONE";
            if (visibility == "PUBLIC" && string.IsNullOrWhiteSpace(exam.ShareSlug))
            {
                exam.ShareSlug = $"exam-{exam.Id}-{Guid.NewGuid().ToString("N")[..6]}";
                exam.QrEnabledOnPrint = true;
            }
            exam.UpdatedAt = nowUtc;
        }

        await _examRepository.SaveChangesAsync(cancellationToken);
        return new BulkActionResultDto { AffectedCount = exams.Count };
    }

    public async Task<BulkActionResultDto> BulkSoftDeleteAsync(
        long lecturerId,
        BulkDeleteExamsRequestDto request,
        CancellationToken cancellationToken = default)
    {
        List<long> examIds = NormalizeExamIds(request.ExamIds);

        List<Exam> exams = await _examRepository.GetByIdsForOwnerAsync(examIds, lecturerId, cancellationToken);
        if (exams.Count == 0)
        {
            throw new AppException(404, "Không tìm thấy bài kiểm tra nào hợp lệ để xóa.");
        }

        DateTime nowUtc = DateTime.UtcNow;
        foreach (Exam exam in exams)
        {
            exam.DeletedAt = nowUtc;
            exam.UpdatedAt = nowUtc;
        }

        await _examRepository.SaveChangesAsync(cancellationToken);
        return new BulkActionResultDto { AffectedCount = exams.Count };
    }

    private static List<long> NormalizeExamIds(List<long>? examIds)
    {
        List<long> distinct = (examIds ?? new List<long>()).Where(id => id > 0).Distinct().ToList();
        if (distinct.Count == 0)
        {
            throw new AppException(400, "Vui lòng chọn ít nhất 1 bài kiểm tra.");
        }
        return distinct;
    }

    public async Task<List<PublicExamStatDto>> GetPublicStatsAsync(long lecturerId, CancellationToken cancellationToken = default)
    {
        List<Exam> publicExams = (await _examRepository.GetActiveByOwnerAsync(lecturerId, cancellationToken))
            .Where(e => e.Visibility == "PUBLIC")
            .ToList();

        List<long> ids = publicExams.Select(e => e.Id).ToList();
        Dictionary<long, double> avgScores = await _examRepository.GetAverageScoresByExamIdsAsync(ids, cancellationToken);

        return publicExams.Select(e => new PublicExamStatDto
        {
            Id = e.Id,
            Title = e.Title,
            AnswerVisibility = e.AnswerVisibility,
            PdfDownloadCount = e.PdfDownloadCount,
            OnlineAttemptCount = e.OnlineAttemptCount,
            AverageScore = avgScores.GetValueOrDefault(e.Id, 0)
        }).ToList();
    }

    public async Task<List<QuestionAnalyticsDto>> GetExamAnalyticsAsync(long lecturerId, long examId, CancellationToken cancellationToken = default)
    {
        Exam exam = await _examRepository.GetByIdForOwnerAsync(examId, lecturerId, includeQuestions: true, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");

        List<AttemptAnswer> answers = await _examRepository.GetSubmittedAnswersByExamIdAsync(examId, cancellationToken);
        Dictionary<long, List<AttemptAnswer>> answersByQuestion = answers
            .GroupBy(a => a.QuestionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return exam.ExamQuestions
            .OrderBy(q => q.QuestionOrder)
            .Select(q =>
            {
                List<AttemptAnswer> list = answersByQuestion.GetValueOrDefault(q.Id, new List<AttemptAnswer>());
                int total = list.Count;
                int wrong = list.Count(a => a.IsCorrect == false);
                double wrongRate = total == 0 ? 0 : Math.Round(wrong * 100.0 / total, 1);

                return new QuestionAnalyticsDto
                {
                    QuestionId = q.Id,
                    QuestionOrder = q.QuestionOrder,
                    Content = q.Content,
                    TotalAnswers = total,
                    WrongCount = wrong,
                    WrongRate = wrongRate
                };
            })
            .OrderByDescending(x => x.WrongRate)
            .ThenBy(x => x.QuestionOrder)
            .ToList();
    }

    public async Task RequestModerationReviewAsync(long lecturerId, long examId, CancellationToken cancellationToken = default)
    {
        Exam exam = await _examRepository.GetByIdForOwnerAsync(examId, lecturerId, false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");

        if (!exam.IsModeratedHidden)
        {
            throw new AppException(400, "Bài kiểm tra này không ở trạng thái bị Quản trị viên ẩn.");
        }

        if (!exam.ModeratedBy.HasValue || _notificationRepository is null)
        {
            throw new AppException(400, "Không xác định được Quản trị viên phụ trách kiểm duyệt đề này.");
        }

        DateTime requestedAt = DateTime.UtcNow;
        if (exam.ModeratedAt.HasValue && requestedAt <= exam.ModeratedAt.Value)
        {
            // Exams store DATETIME2(3); keep the request timestamp strictly after the hide timestamp.
            requestedAt = exam.ModeratedAt.Value.AddMilliseconds(1);
        }

        exam.UpdatedAt = requestedAt;
        string title = $"Đề nghị duyệt lại đề \"{exam.Title}\"";
        await _notificationRepository.AddAsync(new Notification
        {
            UserId = exam.ModeratedBy.Value,
            Type = "EXAM_MODERATION",
            Title = title.Length > 255 ? title[..255] : title,
            Message = "Giáo viên đã chỉnh sửa nội dung bài kiểm tra và đề nghị Quản trị viên kiểm tra để khôi phục hiển thị.",
            ReferenceType = "EXAM",
            ReferenceId = exam.Id,
            IsRead = false,
            CreatedAt = requestedAt
        }, cancellationToken);
        await _notificationRepository.SaveChangesAsync(cancellationToken);
    }

    private static LecturerExamSummaryDto MapToSummary(Exam exam, Dictionary<long, Folder> folderMap)
    {
        (string subjectName, string gradeLevelName) = ResolveHierarchyLabels(exam.FolderId, folderMap);
        return new LecturerExamSummaryDto
        {
            Id = exam.Id,
            FolderId = exam.FolderId,
            FolderPath = BuildFolderPath(exam.FolderId, folderMap),
            SubjectName = subjectName,
            GradeLevelName = gradeLevelName,
            Title = exam.Title,
            MaterialType = exam.MaterialType,
            DefaultPaperSize = exam.DefaultPaperSize,
            Visibility = exam.Visibility,
            AnswerVisibility = exam.AnswerVisibility,
            HasAnswerKey = exam.HasAnswerKey,
            IsModeratedHidden = exam.IsModeratedHidden,
            ModerationReason = exam.ModerationReason,
            QuestionCount = exam.QuestionCount,
            ShareSlug = exam.ShareSlug,
            PdfDownloadCount = exam.PdfDownloadCount,
            OnlineAttemptCount = exam.OnlineAttemptCount,
            UpdatedAt = exam.UpdatedAt
        };
    }

    private static (string SubjectName, string GradeLevelName) ResolveHierarchyLabels(long folderId, Dictionary<long, Folder> folderMap)
    {
        string? subjectName = null;
        string? gradeLevelName = null;
        long? currentId = folderId;

        while (currentId.HasValue && folderMap.TryGetValue(currentId.Value, out Folder? current))
        {
            subjectName ??= current.Subject?.Name;
            gradeLevelName ??= current.GradeLevel?.Name;
            currentId = current.ParentId;
        }

        return (subjectName ?? "Chưa phân loại", gradeLevelName ?? "—");
    }

    private static string BuildFolderPath(long folderId, Dictionary<long, Folder> folderMap)
    {
        var names = new List<string>();
        long? currentId = folderId;

        while (currentId.HasValue && folderMap.TryGetValue(currentId.Value, out Folder? folder))
        {
            names.Add(folder.Name);
            currentId = folder.ParentId;
        }

        names.Reverse();
        return names.Count > 0 ? string.Join(" / ", names) : "Chưa phân loại";
    }

    private static HashSet<long> CollectSubtreeIds(long rootId, List<Folder> allFolders)
    {
        var result = new HashSet<long> { rootId };
        var queue = new Queue<long>();
        queue.Enqueue(rootId);

        while (queue.Count > 0)
        {
            long currentId = queue.Dequeue();
            foreach (Folder child in allFolders.Where(f => f.ParentId == currentId))
            {
                if (result.Add(child.Id))
                {
                    queue.Enqueue(child.Id);
                }
            }
        }

        return result;
    }

    private async Task EnsureUniqueTitlesInFolderAsync(
        long lecturerId,
        Folder targetFolder,
        IReadOnlyCollection<Exam> incomingExams,
        CancellationToken cancellationToken)
    {
        var seenIncoming = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Exam incoming in incomingExams)
        {
            string normalized = (incoming.Title ?? string.Empty).Trim();
            if (!seenIncoming.Add(normalized))
            {
                throw new AppException(409, $"Có bài kiểm tra trùng tên \"{incoming.Title}\" khi di chuyển vào cùng thư mục.");
            }
        }

        HashSet<long> incomingIds = incomingExams.Where(e => e.Id > 0).Select(e => e.Id).ToHashSet();
        List<Exam> activeExams = await _examRepository.GetActiveByOwnerAsync(lecturerId, cancellationToken);
        var existingTitles = activeExams
            .Where(e => e.FolderId == targetFolder.Id && !incomingIds.Contains(e.Id))
            .Select(e => (e.Title ?? string.Empty).Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Exam? duplicate = incomingExams.FirstOrDefault(e => existingTitles.Contains((e.Title ?? string.Empty).Trim()));
        if (duplicate is not null)
        {
            throw new AppException(409, $"Thư mục \"{targetFolder.Name}\" đã có bài kiểm tra tên \"{duplicate.Title}\".");
        }
    }
}
