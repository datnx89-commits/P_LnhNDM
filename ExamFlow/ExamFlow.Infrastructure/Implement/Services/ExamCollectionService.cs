using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class ExamCollectionService : IExamCollectionService
{
    private readonly IExamCollectionRepository _collectionRepository;

    public ExamCollectionService(IExamCollectionRepository collectionRepository)
    {
        _collectionRepository = collectionRepository;
    }

    public async Task<List<ExamCollectionSummaryDto>> GetMyCollectionsAsync(long lecturerId, CancellationToken cancellationToken = default)
    {
        List<ExamCollection> collections = await _collectionRepository.GetActiveByOwnerAsync(lecturerId, cancellationToken);
        return collections.Select(MapToSummary).ToList();
    }

    public async Task<ExamCollectionDetailDto> GetDetailAsync(long lecturerId, long collectionId, CancellationToken cancellationToken = default)
    {
        ExamCollection collection = await _collectionRepository.GetByIdForOwnerAsync(collectionId, lecturerId, includeItems: true, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy Bộ đề ôn tập.");

        return MapToDetail(collection);
    }

    public async Task<ExamCollectionDetailDto> CreateAsync(long lecturerId, SaveCollectionRequestDto request, CancellationToken cancellationToken = default)
    {
        string title = (request.Title ?? string.Empty).Trim();
        if (title.Length < 2)
        {
            throw new AppException(400, "Tên bộ đề cần có tối thiểu 2 ký tự.");
        }

        string visibility = NormalizeVisibility(request.Visibility);
        List<long> distinctExamIds = (request.ExamIds ?? new List<long>()).Distinct().ToList();
        await EnsureAllExamsArePublicAsync(lecturerId, distinctExamIds, cancellationToken);

        DateTime nowUtc = DateTime.UtcNow;
        var collection = new ExamCollection
        {
            OwnerId = lecturerId,
            Title = title,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            SubjectId = request.SubjectId,
            GradeLevelId = request.GradeLevelId,
            Visibility = visibility,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        };

        for (int i = 0; i < distinctExamIds.Count; i++)
        {
            collection.ExamCollectionItems.Add(new ExamCollectionItem
            {
                ExamId = distinctExamIds[i],
                ItemOrder = i + 1,
                CreatedAt = nowUtc
            });
        }

        await _collectionRepository.AddAsync(collection, cancellationToken);
        await _collectionRepository.SaveChangesAsync(cancellationToken);

        return await GetDetailAsync(lecturerId, collection.Id, cancellationToken);
    }

    public async Task<ExamCollectionDetailDto> UpdateAsync(
        long lecturerId,
        long collectionId,
        SaveCollectionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ExamCollection collection = await _collectionRepository.GetByIdForOwnerAsync(collectionId, lecturerId, includeItems: true, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy Bộ đề ôn tập.");

        string title = (request.Title ?? string.Empty).Trim();
        if (title.Length < 2)
        {
            throw new AppException(400, "Tên bộ đề cần có tối thiểu 2 ký tự.");
        }

        string visibility = NormalizeVisibility(request.Visibility);
        List<long> distinctExamIds = (request.ExamIds ?? new List<long>()).Distinct().ToList();
        await EnsureAllExamsArePublicAsync(lecturerId, distinctExamIds, cancellationToken);

        DateTime nowUtc = DateTime.UtcNow;
        collection.Title = title;
        collection.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        collection.SubjectId = request.SubjectId;
        collection.GradeLevelId = request.GradeLevelId;
        collection.Visibility = visibility;
        collection.UpdatedAt = nowUtc;

        _collectionRepository.RemoveItems(collection.ExamCollectionItems.ToList());
        collection.ExamCollectionItems.Clear();

        for (int i = 0; i < distinctExamIds.Count; i++)
        {
            collection.ExamCollectionItems.Add(new ExamCollectionItem
            {
                CollectionId = collection.Id,
                ExamId = distinctExamIds[i],
                ItemOrder = i + 1,
                CreatedAt = nowUtc
            });
        }

        await _collectionRepository.SaveChangesAsync(cancellationToken);
        return await GetDetailAsync(lecturerId, collection.Id, cancellationToken);
    }

    public async Task<ExamCollectionDetailDto> AddExamAsync(
        long lecturerId,
        long collectionId,
        AddCollectionExamRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.ExamId <= 0)
        {
            throw new AppException(400, "Mã bài kiểm tra không hợp lệ.");
        }

        ExamCollection collection = await _collectionRepository.GetByIdForOwnerAsync(collectionId, lecturerId, includeItems: true, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy Bộ đề ôn tập.");

        if (collection.ExamCollectionItems.Any(i => i.ExamId == request.ExamId))
        {
            throw new AppException(409, "Bài kiểm tra này đã có trong Bộ đề.");
        }

        List<Exam> addedExams = await EnsureAllExamsArePublicAsync(lecturerId, new List<long> { request.ExamId }, cancellationToken);
        string addedTitle = (addedExams[0].Title ?? string.Empty).Trim();
        bool duplicateTitleInCollection = !string.IsNullOrEmpty(addedTitle) && collection.ExamCollectionItems
            .Any(i => i.Exam is not null && i.Exam.DeletedAt == null
                && string.Equals((i.Exam.Title ?? string.Empty).Trim(), addedTitle, StringComparison.OrdinalIgnoreCase));
        if (duplicateTitleInCollection)
        {
            throw new AppException(409, $"Bộ đề đã có bài kiểm tra trùng tên \"{addedTitle}\".");
        }

        int nextOrder = collection.ExamCollectionItems.Count == 0
            ? 1
            : collection.ExamCollectionItems.Max(i => i.ItemOrder) + 1;

        DateTime nowUtc = DateTime.UtcNow;
        collection.ExamCollectionItems.Add(new ExamCollectionItem
        {
            CollectionId = collection.Id,
            ExamId = request.ExamId,
            ItemOrder = nextOrder,
            CreatedAt = nowUtc
        });
        collection.UpdatedAt = nowUtc;

        await _collectionRepository.SaveChangesAsync(cancellationToken);
        return await GetDetailAsync(lecturerId, collection.Id, cancellationToken);
    }

    public async Task<ExamCollectionDetailDto> RemoveExamAsync(
        long lecturerId,
        long collectionId,
        long examId,
        CancellationToken cancellationToken = default)
    {
        ExamCollection collection = await _collectionRepository.GetByIdForOwnerAsync(collectionId, lecturerId, includeItems: true, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy Bộ đề ôn tập.");

        ExamCollectionItem target = collection.ExamCollectionItems.FirstOrDefault(i => i.ExamId == examId)
            ?? throw new AppException(404, "Bài kiểm tra không nằm trong Bộ đề này.");

        _collectionRepository.RemoveItems(new[] { target });
        collection.ExamCollectionItems.Remove(target);

        int order = 1;
        foreach (ExamCollectionItem remaining in collection.ExamCollectionItems.OrderBy(i => i.ItemOrder))
        {
            remaining.ItemOrder = order++;
        }

        collection.UpdatedAt = DateTime.UtcNow;
        await _collectionRepository.SaveChangesAsync(cancellationToken);
        return await GetDetailAsync(lecturerId, collection.Id, cancellationToken);
    }

    public async Task<ExamCollectionDetailDto> CloneAsync(
        long lecturerId,
        long collectionId,
        CloneCollectionRequestDto? request = null,
        CancellationToken cancellationToken = default)
    {
        ExamCollection source = await _collectionRepository.GetByIdForOwnerAsync(collectionId, lecturerId, includeItems: true, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy Bộ đề ôn tập.");

        string title = string.IsNullOrWhiteSpace(request?.Title)
            ? $"{source.Title} (Bản sao)"
            : request.Title.Trim();

        if (title.Length < 2)
        {
            throw new AppException(400, "Tên bộ đề cần có tối thiểu 2 ký tự.");
        }

        DateTime nowUtc = DateTime.UtcNow;
        var clone = new ExamCollection
        {
            OwnerId = lecturerId,
            Title = title,
            Description = source.Description,
            SubjectId = source.SubjectId,
            GradeLevelId = source.GradeLevelId,
            Visibility = "PRIVATE",
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        };

        List<long> activeExamIds = source.ExamCollectionItems
            .Where(i => i.Exam is not null && i.Exam.DeletedAt == null && i.Exam.Visibility == "PUBLIC")
            .OrderBy(i => i.ItemOrder)
            .Select(i => i.ExamId)
            .Distinct()
            .ToList();

        for (int i = 0; i < activeExamIds.Count; i++)
        {
            clone.ExamCollectionItems.Add(new ExamCollectionItem
            {
                ExamId = activeExamIds[i],
                ItemOrder = i + 1,
                CreatedAt = nowUtc
            });
        }

        await _collectionRepository.AddAsync(clone, cancellationToken);
        await _collectionRepository.SaveChangesAsync(cancellationToken);

        return await GetDetailAsync(lecturerId, clone.Id, cancellationToken);
    }

    public async Task<ShareSlugResponseDto> GetOrCreateShareSlugAsync(long lecturerId, long collectionId, CancellationToken cancellationToken = default)
    {
        ExamCollection collection = await _collectionRepository.GetByIdForOwnerAsync(collectionId, lecturerId, false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy Bộ đề ôn tập.");

        if (collection.Visibility != "PUBLIC")
        {
            throw new AppException(400, "Chỉ Bộ đề ở trạng thái Công khai mới có thể tạo Link & mã QR chia sẻ.");
        }

        if (string.IsNullOrWhiteSpace(collection.ShareSlug))
        {
            collection.ShareSlug = $"col-{collection.Id}-{Guid.NewGuid().ToString("N")[..8]}";
            collection.UpdatedAt = DateTime.UtcNow;
            await _collectionRepository.SaveChangesAsync(cancellationToken);
        }

        return new ShareSlugResponseDto { ShareSlug = collection.ShareSlug };
    }

    public async Task SoftDeleteAsync(long lecturerId, long collectionId, CancellationToken cancellationToken = default)
    {
        ExamCollection collection = await _collectionRepository.GetByIdForOwnerAsync(collectionId, lecturerId, false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy Bộ đề ôn tập.");

        // BR-15: Chỉ xóa mềm danh sách Bộ đề, không xóa các bài kiểm tra gốc trong kho cá nhân.
        DateTime nowUtc = DateTime.UtcNow;
        collection.DeletedAt = nowUtc;
        collection.UpdatedAt = nowUtc;
        await _collectionRepository.SaveChangesAsync(cancellationToken);
    }

    private async Task<List<Exam>> EnsureAllExamsArePublicAsync(long lecturerId, List<long> examIds, CancellationToken cancellationToken)
    {
        if (examIds.Count == 0)
        {
            return new List<Exam>();
        }

        // BR-15: Chỉ các bài kiểm tra đang PUBLIC mới được thêm vào Bộ đề ôn tập.
        List<Exam> validExams = await _collectionRepository.GetPublicExamsByIdsForOwnerAsync(lecturerId, examIds, cancellationToken);
        if (validExams.Count != examIds.Count)
        {
            throw new AppException(400, "Chỉ các bài kiểm tra của bạn đang ở trạng thái Công khai (PUBLIC) mới được thêm vào Bộ đề.");
        }

        var seenTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Exam exam in validExams)
        {
            string normalizedTitle = (exam.Title ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(normalizedTitle) && !seenTitles.Add(normalizedTitle))
            {
                throw new AppException(409, $"Không thể thêm nhiều bài kiểm tra trùng tên \"{normalizedTitle}\" vào cùng một Bộ đề.");
            }
        }

        return validExams;
    }

    private static string NormalizeVisibility(string visibility)
    {
        string normalized = (visibility ?? "PRIVATE").Trim().ToUpperInvariant();
        if (normalized != "PRIVATE" && normalized != "PUBLIC")
        {
            throw new AppException(400, "Trạng thái hiển thị chỉ được là PRIVATE hoặc PUBLIC.");
        }
        return normalized;
    }

    private static ExamCollectionSummaryDto MapToSummary(ExamCollection c)
    {
        return new ExamCollectionSummaryDto
        {
            Id = c.Id,
            SubjectId = c.SubjectId,
            SubjectName = c.Subject?.Name ?? "Chưa phân loại",
            GradeLevelId = c.GradeLevelId,
            GradeLevelName = c.GradeLevel?.Name ?? "—",
            Title = c.Title,
            Description = c.Description,
            Visibility = c.Visibility,
            ShareSlug = c.ShareSlug,
            ExamCount = c.ExamCollectionItems.Count,
            UpdatedAt = c.UpdatedAt
        };
    }

    private static ExamCollectionDetailDto MapToDetail(ExamCollection c)
    {
        var dto = new ExamCollectionDetailDto
        {
            Id = c.Id,
            SubjectId = c.SubjectId,
            SubjectName = c.Subject?.Name ?? "Chưa phân loại",
            GradeLevelId = c.GradeLevelId,
            GradeLevelName = c.GradeLevel?.Name ?? "—",
            Title = c.Title,
            Description = c.Description,
            Visibility = c.Visibility,
            ShareSlug = c.ShareSlug,
            ExamCount = c.ExamCollectionItems.Count,
            UpdatedAt = c.UpdatedAt,
            Exams = c.ExamCollectionItems
                .Where(i => i.Exam is not null && i.Exam.DeletedAt == null)
                .OrderBy(i => i.ItemOrder)
                .Select(i => new LecturerExamSummaryDto
                {
                    Id = i.Exam.Id,
                    FolderId = i.Exam.FolderId,
                    Title = i.Exam.Title,
                    MaterialType = i.Exam.MaterialType,
                    DefaultPaperSize = i.Exam.DefaultPaperSize,
                    Visibility = i.Exam.Visibility,
                    AnswerVisibility = i.Exam.AnswerVisibility,
                    IsModeratedHidden = i.Exam.IsModeratedHidden,
                    ModerationReason = i.Exam.ModerationReason,
                    QuestionCount = i.Exam.QuestionCount,
                    ShareSlug = i.Exam.ShareSlug,
                    PdfDownloadCount = i.Exam.PdfDownloadCount,
                    OnlineAttemptCount = i.Exam.OnlineAttemptCount,
                    UpdatedAt = i.Exam.UpdatedAt
                })
                .ToList()
        };

        return dto;
    }
}
