using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class FolderService : IFolderService
{
    private readonly IFolderRepository _folderRepository;
    private readonly ICatalogRepository _catalogRepository;

    public FolderService(IFolderRepository folderRepository, ICatalogRepository catalogRepository)
    {
        _folderRepository = folderRepository;
        _catalogRepository = catalogRepository;
    }

    public async Task<List<FolderNodeDto>> GetTreeAsync(long lecturerId, CancellationToken cancellationToken = default)
    {
        List<Folder> folders = await _folderRepository.GetActiveByOwnerAsync(lecturerId, cancellationToken);
        Dictionary<long, int> examCounts = await _folderRepository.GetActiveExamCountsByOwnerAsync(lecturerId, cancellationToken);

        // Sắp xếp theo thứ tự cây (cha trước, con ngay sau cha) để FE render đơn giản.
        var ordered = new List<FolderNodeDto>();
        AppendTreeNodes(null, folders, examCounts, ordered);
        return ordered;
    }

    public async Task<FolderDetailDto> GetDetailAsync(long lecturerId, long folderId, CancellationToken cancellationToken = default)
    {
        List<Folder> allFolders = await _folderRepository.GetActiveByOwnerAsync(lecturerId, cancellationToken);
        Folder folder = allFolders.FirstOrDefault(f => f.Id == folderId)
            ?? throw new AppException(404, "Không tìm thấy thư mục.");

        List<long> subtreeIds = CollectSubtreeIds(folderId, allFolders);
        List<Exam> subtreeExams = await _folderRepository.GetActiveExamsInFoldersAsync(lecturerId, subtreeIds, cancellationToken);

        var pathSegments = new List<string>();
        string? subjectName = folder.Subject?.Name;
        string? gradeLevelName = folder.GradeLevel?.Name;

        Folder? cursor = folder;
        while (cursor is not null)
        {
            pathSegments.Insert(0, cursor.Name);
            subjectName ??= cursor.Subject?.Name;
            gradeLevelName ??= cursor.GradeLevel?.Name;
            cursor = cursor.ParentId.HasValue
                ? allFolders.FirstOrDefault(f => f.Id == cursor.ParentId.Value)
                : null;
        }

        return new FolderDetailDto
        {
            Id = folder.Id,
            ParentId = folder.ParentId,
            Level = folder.Level,
            Name = folder.Name,
            FolderPath = string.Join(" / ", pathSegments),
            SubjectName = subjectName,
            GradeLevelName = gradeLevelName,
            SortOrder = folder.SortOrder,
            SubfolderCount = subtreeIds.Count - 1,
            DirectExamCount = subtreeExams.Count(e => e.FolderId == folderId),
            TotalExamCount = subtreeExams.Count,
            PublicExamCount = subtreeExams.Count(e => e.Visibility == "PUBLIC"),
            CreatedAt = folder.CreatedAt,
            UpdatedAt = folder.UpdatedAt
        };
    }

    public async Task<FolderNodeDto> CreateAsync(long lecturerId, CreateFolderRequestDto request, CancellationToken cancellationToken = default)
    {
        DateTime nowUtc = DateTime.UtcNow;
        if (request.SortOrder < 0)
        {
            throw new AppException(400, "Thứ tự sắp xếp phải lớn hơn hoặc bằng 0.");
        }

        // Cấp 1 (BR-06): Bắt buộc gắn với 1 Môn học chuẩn chưa bị ẩn.
        if (!request.ParentId.HasValue)
        {
            if (!request.SubjectId.HasValue)
            {
                throw new AppException(400, "Thư mục cấp 1 bắt buộc phải chọn Môn học chuẩn.");
            }

            Subject subject = await _catalogRepository.GetVisibleSubjectByIdAsync(request.SubjectId.Value, cancellationToken)
                ?? throw new AppException(400, "Môn học không tồn tại hoặc đã bị ẩn.");

            string folderName = string.IsNullOrWhiteSpace(request.Name) ? subject.Name : request.Name.Trim();
            await EnsureUniqueNameInParentAsync(lecturerId, null, folderName, null, cancellationToken);
            var rootFolder = new Folder
            {
                OwnerId = lecturerId,
                ParentId = null,
                Level = 1,
                SubjectId = subject.Id,
                Name = folderName,
                SortOrder = request.SortOrder,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            };

            await _folderRepository.AddAsync(rootFolder, cancellationToken);
            await _folderRepository.SaveChangesAsync(cancellationToken);

            rootFolder.Subject = subject;
            return MapToDto(rootFolder, 0);
        }

        // Cấp 2 trở đi: Kiểm tra thư mục cha thuộc đúng giáo viên này.
        Folder parent = await _folderRepository.GetByIdForOwnerAsync(request.ParentId.Value, lecturerId, false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy thư mục cha.");

        byte nextLevel = (byte)Math.Min(3, parent.Level + 1);
        GradeLevel? gradeLevel = null;
        string name = (request.Name ?? string.Empty).Trim();

        // Cấp 2 (BR-06): Gắn Khối / Lớp chuẩn của Admin, vẫn cho phép giáo viên đặt tên tự do.
        if (parent.Level == 1)
        {
            if (!request.GradeLevelId.HasValue)
            {
                throw new AppException(400, "Thư mục cấp 2 bắt buộc phải chọn Khối / Lớp chuẩn.");
            }

            gradeLevel = await _catalogRepository.GetVisibleGradeLevelByIdAsync(request.GradeLevelId.Value, cancellationToken)
                ?? throw new AppException(400, "Khối / Lớp không tồn tại hoặc đã bị ẩn.");

            if (string.IsNullOrEmpty(name))
            {
                name = gradeLevel.Name;
            }
        }
        else if (string.IsNullOrEmpty(name))
        {
            throw new AppException(400, "Vui lòng nhập tên thư mục con.");
        }

        await EnsureUniqueNameInParentAsync(lecturerId, parent.Id, name, null, cancellationToken);

        var childFolder = new Folder
        {
            OwnerId = lecturerId,
            ParentId = parent.Id,
            Level = nextLevel,
            SubjectId = null,
            GradeLevelId = parent.Level == 1 ? gradeLevel!.Id : null,
            Name = name,
            SortOrder = request.SortOrder,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        };

        await _folderRepository.AddAsync(childFolder, cancellationToken);
        await _folderRepository.SaveChangesAsync(cancellationToken);

        childFolder.GradeLevel = gradeLevel;
        return MapToDto(childFolder, 0, parent.Subject?.Name, gradeLevel?.Name ?? parent.GradeLevel?.Name);
    }

    public async Task<FolderNodeDto> UpdateAsync(
        long lecturerId,
        long folderId,
        UpdateFolderRequestDto request,
        CancellationToken cancellationToken = default)
    {
        Folder folder = await _folderRepository.GetByIdForOwnerAsync(folderId, lecturerId, false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy thư mục.");

        if (request.Name is not null)
        {
            string trimmed = request.Name.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                throw new AppException(400, "Tên thư mục không được để trống.");
            }
            folder.Name = trimmed;
        }

        if (request.SortOrder.HasValue)
        {
            if (request.SortOrder.Value < 0)
            {
                throw new AppException(400, "Thứ tự sắp xếp phải lớn hơn hoặc bằng 0.");
            }
            folder.SortOrder = request.SortOrder.Value;
        }

        if (folder.Level == 1 && request.SubjectId.HasValue && request.SubjectId.Value != folder.SubjectId)
        {
            Subject subject = await _catalogRepository.GetVisibleSubjectByIdAsync(request.SubjectId.Value, cancellationToken)
                ?? throw new AppException(400, "Môn học không tồn tại hoặc đã bị ẩn.");
            folder.SubjectId = subject.Id;
            folder.Subject = subject;
        }

        if (folder.Level == 2 && request.GradeLevelId.HasValue && request.GradeLevelId.Value != folder.GradeLevelId)
        {
            GradeLevel gradeLevel = await _catalogRepository.GetVisibleGradeLevelByIdAsync(request.GradeLevelId.Value, cancellationToken)
                ?? throw new AppException(400, "Khối / Lớp không tồn tại hoặc đã bị ẩn.");
            folder.GradeLevelId = gradeLevel.Id;
            folder.GradeLevel = gradeLevel;
        }

        if (request.ParentId.HasValue && request.ParentId.Value != folder.ParentId)
        {
            if (folder.Level == 1)
            {
                throw new AppException(400, "Thư mục cấp 1 (Môn học) phải nằm ở ngoài cùng.");
            }

            if (request.ParentId.Value == folder.Id)
            {
                throw new AppException(400, "Không thể chuyển thư mục vào chính nó.");
            }

            List<Folder> allFolders = await _folderRepository.GetActiveByOwnerAsync(lecturerId, cancellationToken);
            List<long> descendantIds = CollectSubtreeIds(folder.Id, allFolders);
            if (descendantIds.Contains(request.ParentId.Value))
            {
                throw new AppException(400, "Không thể chuyển thư mục vào thư mục con của nó.");
            }

            Folder newParent = allFolders.FirstOrDefault(f => f.Id == request.ParentId.Value)
                ?? throw new AppException(404, "Không tìm thấy thư mục đích.");

            // Giữ đúng ràng buộc CK_folders_hierarchy của DB: C2 chỉ nằm trong C1, C3 chỉ nằm trong C2/C3.
            if (folder.Level == 2 && newParent.Level != 1)
            {
                throw new AppException(400, "Thư mục cấp 2 chỉ có thể chuyển sang thư mục cha cấp 1.");
            }

            if (folder.Level >= 3 && newParent.Level < 2)
            {
                throw new AppException(400, "Thư mục cấp 3 chỉ có thể chuyển sang thư mục cha cấp 2 trở lên.");
            }

            folder.ParentId = newParent.Id;
        }

        await EnsureUniqueNameInParentAsync(lecturerId, folder.ParentId, folder.Name, folder.Id, cancellationToken);

        folder.UpdatedAt = DateTime.UtcNow;
        await _folderRepository.SaveChangesAsync(cancellationToken);

        Dictionary<long, int> counts = await _folderRepository.GetActiveExamCountsByOwnerAsync(lecturerId, cancellationToken);
        return MapToDto(folder, counts.GetValueOrDefault(folder.Id));
    }

    public async Task UpdateFolderExamsVisibilityAsync(
        long lecturerId,
        long folderId,
        UpdateVisibilityRequestDto request,
        CancellationToken cancellationToken = default)
    {
        string visibility = NormalizeVisibility(request.Visibility);
        string answerVisibility = NormalizeAnswerVisibility(request.AnswerVisibility, visibility);

        List<Folder> allFolders = await _folderRepository.GetActiveByOwnerAsync(lecturerId, cancellationToken);
        if (allFolders.All(f => f.Id != folderId))
        {
            throw new AppException(404, "Không tìm thấy thư mục.");
        }

        List<long> subtreeIds = CollectSubtreeIds(folderId, allFolders);
        List<Exam> exams = await _folderRepository.GetActiveExamsInFoldersAsync(lecturerId, subtreeIds, cancellationToken);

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

        await _folderRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task SoftDeleteAsync(long lecturerId, long folderId, CancellationToken cancellationToken = default)
    {
        List<Folder> allFolders = await _folderRepository.GetActiveByOwnerAsync(lecturerId, cancellationToken);
        if (allFolders.All(f => f.Id != folderId))
        {
            throw new AppException(404, "Không tìm thấy thư mục.");
        }

        // BR-09: Xóa mềm cả thư mục, thư mục con và các bài kiểm tra bên trong vào Thùng rác.
        List<long> subtreeIds = CollectSubtreeIds(folderId, allFolders);
        DateTime nowUtc = DateTime.UtcNow;

        foreach (Folder folder in allFolders.Where(f => subtreeIds.Contains(f.Id)))
        {
            folder.DeletedAt = nowUtc;
            folder.UpdatedAt = nowUtc;
        }

        List<Exam> exams = await _folderRepository.GetActiveExamsInFoldersAsync(lecturerId, subtreeIds, cancellationToken);
        foreach (Exam exam in exams)
        {
            exam.DeletedAt = nowUtc;
            exam.UpdatedAt = nowUtc;
        }

        await _folderRepository.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureUniqueNameInParentAsync(
        long lecturerId,
        long? parentId,
        string name,
        long? excludeFolderId,
        CancellationToken cancellationToken)
    {
        List<Folder> existing = await _folderRepository.GetActiveByOwnerAsync(lecturerId, cancellationToken);
        bool duplicated = existing.Any(f =>
            f.ParentId == parentId
            && f.Id != excludeFolderId
            && string.Equals(f.Name.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase));

        if (duplicated)
        {
            throw new AppException(409, $"Thư mục \"{name}\" đã tồn tại trong cùng vị trí này.");
        }
    }

    private static void AppendTreeNodes(
        long? parentId,
        List<Folder> allFolders,
        Dictionary<long, int> examCounts,
        List<FolderNodeDto> output,
        string? inheritedSubjectName = null,
        string? inheritedGradeLevelName = null)
    {
        foreach (Folder folder in allFolders.Where(f => f.ParentId == parentId))
        {
            string? subjectName = folder.Subject?.Name ?? inheritedSubjectName;
            string? gradeLevelName = folder.GradeLevel?.Name ?? inheritedGradeLevelName;
            output.Add(MapToDto(folder, examCounts.GetValueOrDefault(folder.Id), subjectName, gradeLevelName));
            AppendTreeNodes(folder.Id, allFolders, examCounts, output, subjectName, gradeLevelName);
        }
    }

    private static List<long> CollectSubtreeIds(long rootId, List<Folder> allFolders)
    {
        var result = new List<long> { rootId };
        var queue = new Queue<long>();
        queue.Enqueue(rootId);

        while (queue.Count > 0)
        {
            long currentId = queue.Dequeue();
            foreach (Folder child in allFolders.Where(f => f.ParentId == currentId))
            {
                result.Add(child.Id);
                queue.Enqueue(child.Id);
            }
        }

        return result;
    }

    private static FolderNodeDto MapToDto(
        Folder folder,
        int examCount,
        string? subjectName = null,
        string? gradeLevelName = null)
    {
        return new FolderNodeDto
        {
            Id = folder.Id,
            ParentId = folder.ParentId,
            Level = folder.Level,
            SubjectId = folder.SubjectId,
            SubjectName = subjectName ?? folder.Subject?.Name,
            GradeLevelId = folder.GradeLevelId,
            GradeLevelName = gradeLevelName ?? folder.GradeLevel?.Name,
            Name = folder.Name,
            SortOrder = folder.SortOrder,
            ExamCount = examCount,
            CreatedAt = folder.CreatedAt,
            UpdatedAt = folder.UpdatedAt
        };
    }

    private static string NormalizeVisibility(string visibility)
    {
        string normalized = (visibility ?? string.Empty).Trim().ToUpperInvariant();
        if (normalized != "PRIVATE" && normalized != "PUBLIC")
        {
            throw new AppException(400, "Trạng thái hiển thị chỉ được là PRIVATE hoặc PUBLIC.");
        }
        return normalized;
    }

    private static string NormalizeAnswerVisibility(string answerVisibility, string visibility)
    {
        if (visibility == "PRIVATE")
        {
            return "NONE";
        }

        string normalized = (answerVisibility ?? "NONE").Trim().ToUpperInvariant();
        if (normalized != "NONE" && normalized != "WITH_ANSWERS")
        {
            throw new AppException(400, "Chế độ đáp án chỉ được là NONE hoặc WITH_ANSWERS.");
        }
        return normalized;
    }
}
