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

    public async Task<FolderNodeDto> CreateAsync(long lecturerId, CreateFolderRequestDto request, CancellationToken cancellationToken = default)
    {
        DateTime nowUtc = DateTime.UtcNow;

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
            var rootFolder = new Folder
            {
                OwnerId = lecturerId,
                ParentId = null,
                Level = 1,
                SubjectId = subject.Id,
                Name = folderName,
                SortOrder = 0,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            };

            await _folderRepository.AddAsync(rootFolder, cancellationToken);
            await _folderRepository.SaveChangesAsync(cancellationToken);

            rootFolder.Subject = subject;
            return MapToDto(rootFolder, 0);
        }

        // Cấp 2 trở đi: Kiểm tra thư mục cha thuộc đúng giảng viên này.
        Folder parent = await _folderRepository.GetByIdForOwnerAsync(request.ParentId.Value, lecturerId, false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy thư mục cha.");

        byte nextLevel = (byte)Math.Min(3, parent.Level + 1);
        GradeLevel? gradeLevel = null;
        string name = (request.Name ?? string.Empty).Trim();

        // Cấp 2 (BR-06): Gắn Lớp / Khối lớp chuẩn (CK_folders_hierarchy: subject_id phải NULL ở cấp >= 2).
        if (parent.Level == 1)
        {
            if (!request.GradeLevelId.HasValue)
            {
                throw new AppException(400, "Thư mục cấp 2 bắt buộc phải chọn Lớp / Khối lớp chuẩn.");
            }

            gradeLevel = await _catalogRepository.GetVisibleGradeLevelByIdAsync(request.GradeLevelId.Value, cancellationToken)
                ?? throw new AppException(400, "Lớp / Khối lớp không tồn tại hoặc đã bị ẩn.");

            if (string.IsNullOrEmpty(name))
            {
                name = gradeLevel.Name;
            }
        }
        else if (string.IsNullOrEmpty(name))
        {
            throw new AppException(400, "Vui lòng nhập tên thư mục con.");
        }

        var childFolder = new Folder
        {
            OwnerId = lecturerId,
            ParentId = parent.Id,
            Level = nextLevel,
            SubjectId = null,
            GradeLevelId = parent.Level == 1 ? gradeLevel!.Id : null,
            Name = name,
            SortOrder = 0,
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
            folder.SortOrder = request.SortOrder.Value;
        }

        if (request.ParentId.HasValue && request.ParentId.Value != folder.ParentId)
        {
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

            folder.ParentId = newParent.Id;
            folder.Level = (byte)Math.Min(3, newParent.Level + 1);
            folder.SubjectId = null;
            if (folder.Level >= 3)
            {
                folder.GradeLevelId = null;
            }
        }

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
            exam.AnswerVisibility = answerVisibility;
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
            ExamCount = examCount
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
