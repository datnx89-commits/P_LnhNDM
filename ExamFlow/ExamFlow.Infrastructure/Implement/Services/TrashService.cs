using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class TrashService : ITrashService
{
    private const int RetentionDays = 30;
    private readonly ITrashRepository _trashRepository;

    public TrashService(ITrashRepository trashRepository)
    {
        _trashRepository = trashRepository;
    }

    public async Task<List<TrashItemDto>> GetTrashAsync(long lecturerId, string? type, CancellationToken cancellationToken = default)
    {
        string filter = string.IsNullOrWhiteSpace(type) ? "ALL" : type.Trim().ToUpperInvariant();
        DateTime nowUtc = DateTime.UtcNow;

        // BR-09: Tự động xóa vĩnh viễn các mục đã quá 30 ngày trong Thùng rác trước khi hiển thị.
        await PurgeExpiredItemsAsync(lecturerId, nowUtc, cancellationToken);

        var items = new List<TrashItemDto>();

        List<Folder> deletedFolders = (filter == "ALL" || filter == "FOLDER" || filter == "EXAM")
            ? await _trashRepository.GetDeletedFoldersAsync(lecturerId, cancellationToken)
            : new List<Folder>();
        HashSet<long> deletedFolderIds = deletedFolders.Select(f => f.Id).ToHashSet();

        List<Exam> deletedExams = (filter == "ALL" || filter == "FOLDER" || filter == "EXAM")
            ? await _trashRepository.GetDeletedExamsAsync(lecturerId, cancellationToken)
            : new List<Exam>();

        if (filter == "ALL" || filter == "FOLDER")
        {
            // Chỉ hiện thư mục cao nhất của mỗi nhánh đã xóa, không phân mảnh thư mục con ra từng dòng.
            foreach (Folder folder in deletedFolders.Where(f => !f.ParentId.HasValue || !deletedFolderIds.Contains(f.ParentId.Value)))
            {
                List<long> subtreeIds = CollectSubtreeIds(folder.Id, deletedFolders);
                int childFolderCount = subtreeIds.Count - 1;
                int childExamCount = deletedExams.Count(e => subtreeIds.Contains(e.FolderId));
                string displayName = FormatFolderTrashName(folder.Name, childFolderCount, childExamCount);
                items.Add(ToTrashItem(folder.Id, "FOLDER", displayName, folder.DeletedAt!.Value, nowUtc));
            }
        }

        if (filter == "ALL" || filter == "EXAM")
        {
            // Chỉ hiện bài kiểm tra bị xóa lẻ (thư mục chứa nó vẫn còn hoạt động).
            items.AddRange(deletedExams
                .Where(e => !deletedFolderIds.Contains(e.FolderId))
                .Select(e => ToTrashItem(e.Id, "EXAM", e.Title, e.DeletedAt!.Value, nowUtc)));
        }

        if (filter == "ALL" || filter == "COLLECTION")
        {
            List<ExamCollection> collections = await _trashRepository.GetDeletedCollectionsAsync(lecturerId, cancellationToken);
            items.AddRange(collections.Select(c => ToTrashItem(c.Id, "COLLECTION", c.Title, c.DeletedAt!.Value, nowUtc)));
        }

        return items.OrderByDescending(i => i.DeletedAt).ToList();
    }

    public async Task RestoreAsync(long lecturerId, string type, long id, CancellationToken cancellationToken = default)
    {
        string itemType = (type ?? string.Empty).Trim().ToUpperInvariant();
        DateTime nowUtc = DateTime.UtcNow;

        if (itemType == "FOLDER")
        {
            List<Folder> deletedFolders = await _trashRepository.GetDeletedFoldersAsync(lecturerId, cancellationToken);
            Folder root = deletedFolders.FirstOrDefault(f => f.Id == id)
                ?? throw new AppException(404, "Không tìm thấy thư mục trong Thùng rác.");

            if (root.ParentId.HasValue && !await _trashRepository.FolderExistsActiveAsync(root.ParentId.Value, lecturerId, cancellationToken))
            {
                throw new AppException(400, "Vui lòng khôi phục thư mục cha trước khi khôi phục thư mục con.");
            }

            // Khôi phục trọn nhánh: thư mục cha + toàn bộ thư mục con + bài kiểm tra bên trong.
            HashSet<long> subtreeIds = CollectSubtreeIds(id, deletedFolders).ToHashSet();
            foreach (Folder toRestore in deletedFolders.Where(f => subtreeIds.Contains(f.Id)))
            {
                toRestore.DeletedAt = null;
                toRestore.UpdatedAt = nowUtc;
            }

            List<Exam> deletedExams = await _trashRepository.GetDeletedExamsAsync(lecturerId, cancellationToken);
            foreach (Exam exam in deletedExams.Where(e => subtreeIds.Contains(e.FolderId)))
            {
                exam.DeletedAt = null;
                exam.UpdatedAt = nowUtc;
            }

            await _trashRepository.SaveChangesAsync(cancellationToken);
            return;
        }

        if (itemType == "EXAM")
        {
            Exam exam = await _trashRepository.GetDeletedExamByIdAsync(id, lecturerId, cancellationToken)
                ?? throw new AppException(404, "Không tìm thấy bài kiểm tra trong Thùng rác.");

            if (!await _trashRepository.FolderExistsActiveAsync(exam.FolderId, lecturerId, cancellationToken))
            {
                throw new AppException(400, "Vui lòng khôi phục thư mục chứa bài kiểm tra này trước.");
            }

            exam.DeletedAt = null;
            exam.UpdatedAt = nowUtc;
            await _trashRepository.SaveChangesAsync(cancellationToken);
            return;
        }

        if (itemType == "COLLECTION")
        {
            ExamCollection collection = await _trashRepository.GetDeletedCollectionByIdAsync(id, lecturerId, cancellationToken)
                ?? throw new AppException(404, "Không tìm thấy bộ đề trong Thùng rác.");

            collection.DeletedAt = null;
            collection.UpdatedAt = nowUtc;
            await _trashRepository.SaveChangesAsync(cancellationToken);
            return;
        }

        throw new AppException(400, "Loại mục Thùng rác không hợp lệ (chỉ nhận FOLDER, EXAM hoặc COLLECTION).");
    }

    public async Task<BulkActionResultDto> RestoreAllAsync(long lecturerId, CancellationToken cancellationToken = default)
    {
        DateTime nowUtc = DateTime.UtcNow;
        int affected = 0;

        List<Folder> deletedFolders = await _trashRepository.GetDeletedFoldersAsync(lecturerId, cancellationToken);
        foreach (Folder folder in deletedFolders)
        {
            folder.DeletedAt = null;
            folder.UpdatedAt = nowUtc;
            affected++;
        }

        List<Exam> deletedExams = await _trashRepository.GetDeletedExamsAsync(lecturerId, cancellationToken);
        foreach (Exam exam in deletedExams)
        {
            exam.DeletedAt = null;
            exam.UpdatedAt = nowUtc;
            affected++;
        }

        List<ExamCollection> deletedCollections = await _trashRepository.GetDeletedCollectionsAsync(lecturerId, cancellationToken);
        foreach (ExamCollection collection in deletedCollections)
        {
            collection.DeletedAt = null;
            collection.UpdatedAt = nowUtc;
            affected++;
        }

        if (affected > 0)
        {
            await _trashRepository.SaveChangesAsync(cancellationToken);
        }

        return new BulkActionResultDto { AffectedCount = affected };
    }

    public async Task PermanentDeleteAsync(long lecturerId, string type, long id, CancellationToken cancellationToken = default)
    {
        string itemType = (type ?? string.Empty).Trim().ToUpperInvariant();

        if (itemType == "EXAM")
        {
            Exam exam = await _trashRepository.GetDeletedExamByIdAsync(id, lecturerId, cancellationToken)
                ?? throw new AppException(404, "Không tìm thấy bài kiểm tra trong Thùng rác.");

            // Xóa vĩnh viễn Exam qua Stored Procedure dbo.sp_hard_delete_exam theo thiết kế DB.
            await _trashRepository.HardDeleteExamAsync(exam.Id, cancellationToken);
            return;
        }

        if (itemType == "FOLDER")
        {
            List<Folder> deletedFolders = await _trashRepository.GetDeletedFoldersAsync(lecturerId, cancellationToken);
            if (deletedFolders.All(f => f.Id != id))
            {
                throw new AppException(404, "Không tìm thấy thư mục trong Thùng rác.");
            }

            // Thu thập toàn bộ nhánh thư mục con (cha trước, con sau).
            List<long> subtreeIds = CollectSubtreeIds(id, deletedFolders);

            // Xóa vĩnh viễn toàn bộ bài kiểm tra nằm trong các thư mục này trước (tránh lỗi FK_exams_folder).
            List<Exam> deletedExams = await _trashRepository.GetDeletedExamsAsync(lecturerId, cancellationToken);
            foreach (Exam exam in deletedExams.Where(e => subtreeIds.Contains(e.FolderId)))
            {
                await _trashRepository.HardDeleteExamAsync(exam.Id, cancellationToken);
            }

            // Xóa thư mục theo thứ tự ngược (con sâu nhất trước, cha cuối cùng) để không vướng FK_folders_parent.
            Dictionary<long, Folder> folderById = deletedFolders.ToDictionary(f => f.Id);
            for (int i = subtreeIds.Count - 1; i >= 0; i--)
            {
                if (folderById.TryGetValue(subtreeIds[i], out Folder? toRemove))
                {
                    _trashRepository.RemoveFolder(toRemove);
                    await _trashRepository.SaveChangesAsync(cancellationToken);
                }
            }
            return;
        }

        if (itemType == "COLLECTION")
        {
            ExamCollection collection = await _trashRepository.GetDeletedCollectionByIdAsync(id, lecturerId, cancellationToken)
                ?? throw new AppException(404, "Không tìm thấy bộ đề trong Thùng rác.");

            _trashRepository.RemoveCollection(collection);
            await _trashRepository.SaveChangesAsync(cancellationToken);
            return;
        }

        throw new AppException(400, "Loại mục Thùng rác không hợp lệ (chỉ nhận FOLDER, EXAM hoặc COLLECTION).");
    }

    public async Task<BulkActionResultDto> EmptyTrashAsync(long lecturerId, CancellationToken cancellationToken = default)
    {
        int affected = 0;

        // 1. Xóa vĩnh viễn toàn bộ bài kiểm tra trước qua sp_hard_delete_exam để không vướng FK_exams_folder.
        List<Exam> deletedExams = await _trashRepository.GetDeletedExamsAsync(lecturerId, cancellationToken);
        foreach (Exam exam in deletedExams)
        {
            await _trashRepository.HardDeleteExamAsync(exam.Id, cancellationToken);
            affected++;
        }

        // 2. Xóa thư mục theo thứ tự con sâu nhất trước, cha cuối cùng để không vướng FK_folders_parent.
        List<Folder> deletedFolders = await _trashRepository.GetDeletedFoldersAsync(lecturerId, cancellationToken);
        HashSet<long> deletedFolderIds = deletedFolders.Select(f => f.Id).ToHashSet();
        List<Folder> rootDeletedFolders = deletedFolders
            .Where(f => !f.ParentId.HasValue || !deletedFolderIds.Contains(f.ParentId.Value))
            .ToList();

        Dictionary<long, Folder> deletedFolderMap = deletedFolders.ToDictionary(f => f.Id);
        foreach (Folder root in rootDeletedFolders)
        {
            List<long> subtreeIds = CollectSubtreeIds(root.Id, deletedFolders);
            for (int i = subtreeIds.Count - 1; i >= 0; i--)
            {
                if (deletedFolderMap.TryGetValue(subtreeIds[i], out Folder? tracked))
                {
                    _trashRepository.RemoveFolder(tracked);
                    await _trashRepository.SaveChangesAsync(cancellationToken);
                    affected++;
                }
            }
        }

        // 3. Xóa vĩnh viễn toàn bộ Bộ đề trong Thùng rác.
        List<ExamCollection> deletedCollections = await _trashRepository.GetDeletedCollectionsAsync(lecturerId, cancellationToken);
        foreach (ExamCollection collection in deletedCollections)
        {
            _trashRepository.RemoveCollection(collection);
            affected++;
        }

        if (deletedCollections.Count > 0)
        {
            await _trashRepository.SaveChangesAsync(cancellationToken);
        }

        return new BulkActionResultDto { AffectedCount = affected };
    }

    // Tự động gọi PermanentDeleteAsync cho các mục đã xóa quá 30 ngày.
    private async Task PurgeExpiredItemsAsync(long lecturerId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        DateTime cutoffUtc = nowUtc.AddDays(-RetentionDays);

        List<Folder> deletedFolders = await _trashRepository.GetDeletedFoldersAsync(lecturerId, cancellationToken);
        HashSet<long> deletedFolderIds = deletedFolders.Select(f => f.Id).ToHashSet();
        List<Folder> expiredRootFolders = deletedFolders
            .Where(f => f.DeletedAt <= cutoffUtc && (!f.ParentId.HasValue || !deletedFolderIds.Contains(f.ParentId.Value)))
            .ToList();

        foreach (Folder folder in expiredRootFolders)
        {
            await PermanentDeleteAsync(lecturerId, "FOLDER", folder.Id, cancellationToken);
        }

        List<Exam> deletedExams = await _trashRepository.GetDeletedExamsAsync(lecturerId, cancellationToken);
        foreach (Exam exam in deletedExams.Where(e => e.DeletedAt <= cutoffUtc && !deletedFolderIds.Contains(e.FolderId)))
        {
            await PermanentDeleteAsync(lecturerId, "EXAM", exam.Id, cancellationToken);
        }

        List<ExamCollection> deletedCollections = await _trashRepository.GetDeletedCollectionsAsync(lecturerId, cancellationToken);
        foreach (ExamCollection collection in deletedCollections.Where(c => c.DeletedAt <= cutoffUtc))
        {
            await PermanentDeleteAsync(lecturerId, "COLLECTION", collection.Id, cancellationToken);
        }
    }

    private static string FormatFolderTrashName(string name, int childFolderCount, int childExamCount)
    {
        var parts = new List<string>();
        if (childFolderCount > 0) parts.Add($"{childFolderCount} thư mục con");
        if (childExamCount > 0) parts.Add($"{childExamCount} đề");
        return parts.Count == 0 ? name : $"{name} ({string.Join(", ", parts)})";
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

    private static TrashItemDto ToTrashItem(long id, string itemType, string name, DateTime deletedAt, DateTime nowUtc)
    {
        int elapsedDays = (int)Math.Floor((nowUtc - deletedAt).TotalDays);
        int daysLeft = Math.Max(0, RetentionDays - elapsedDays);

        return new TrashItemDto
        {
            Id = id,
            ItemType = itemType,
            Name = name,
            DeletedAt = deletedAt,
            DaysLeft = daysLeft
        };
    }
}
