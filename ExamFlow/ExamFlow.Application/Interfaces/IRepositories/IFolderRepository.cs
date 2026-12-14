using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IFolderRepository
{
    Task<List<Folder>> GetActiveByOwnerAsync(long ownerId, CancellationToken cancellationToken = default);

    Task<Folder?> GetByIdForOwnerAsync(long id, long ownerId, bool includeDeleted = false, CancellationToken cancellationToken = default);

    Task<Dictionary<long, int>> GetActiveExamCountsByOwnerAsync(long ownerId, CancellationToken cancellationToken = default);

    Task<List<Exam>> GetActiveExamsInFoldersAsync(long ownerId, List<long> folderIds, CancellationToken cancellationToken = default);

    Task AddAsync(Folder folder, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
