using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface ITrashRepository
{
    Task<List<Folder>> GetDeletedFoldersAsync(long ownerId, CancellationToken cancellationToken = default);

    Task<List<Exam>> GetDeletedExamsAsync(long ownerId, CancellationToken cancellationToken = default);

    Task<List<ExamCollection>> GetDeletedCollectionsAsync(long ownerId, CancellationToken cancellationToken = default);

    Task<Folder?> GetDeletedFolderByIdAsync(long id, long ownerId, CancellationToken cancellationToken = default);

    Task<Exam?> GetDeletedExamByIdAsync(long id, long ownerId, CancellationToken cancellationToken = default);

    Task<ExamCollection?> GetDeletedCollectionByIdAsync(long id, long ownerId, CancellationToken cancellationToken = default);

    Task<bool> FolderExistsActiveAsync(long folderId, long ownerId, CancellationToken cancellationToken = default);

    Task HardDeleteExamAsync(long examId, CancellationToken cancellationToken = default);

    void RemoveFolder(Folder folder);

    void RemoveCollection(ExamCollection collection);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
