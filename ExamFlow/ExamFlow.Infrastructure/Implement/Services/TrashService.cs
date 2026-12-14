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
        var items = new List<TrashItemDto>();

        if (filter == "ALL" || filter == "FOLDER")
        {
            List<Folder> folders = await _trashRepository.GetDeletedFoldersAsync(lecturerId, cancellationToken);
            items.AddRange(folders.Select(f => ToTrashItem(f.Id, "FOLDER", f.Name, f.DeletedAt!.Value, nowUtc)));
        }

        if (filter == "ALL" || filter == "EXAM")
        {
            List<Exam> exams = await _trashRepository.GetDeletedExamsAsync(lecturerId, cancellationToken);
            items.AddRange(exams.Select(e => ToTrashItem(e.Id, "EXAM", e.Title, e.DeletedAt!.Value, nowUtc)));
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
            Folder folder = await _trashRepository.GetDeletedFolderByIdAsync(id, lecturerId, cancellationToken)
                ?? throw new AppException(404, "Không tìm thấy thư mục trong Thùng rác.");

            if (folder.ParentId.HasValue && !await _trashRepository.FolderExistsActiveAsync(folder.ParentId.Value, lecturerId, cancellationToken))
            {
                throw new AppException(400, "Vui lòng khôi phục thư mục cha trước khi khôi phục thư mục con.");
            }

            folder.DeletedAt = null;
            folder.UpdatedAt = nowUtc;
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
            Folder folder = await _trashRepository.GetDeletedFolderByIdAsync(id, lecturerId, cancellationToken)
                ?? throw new AppException(404, "Không tìm thấy thư mục trong Thùng rác.");

            _trashRepository.RemoveFolder(folder);
            await _trashRepository.SaveChangesAsync(cancellationToken);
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
