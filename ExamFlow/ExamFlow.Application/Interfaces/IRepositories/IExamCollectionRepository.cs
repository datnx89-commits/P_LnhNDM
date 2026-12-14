using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IExamCollectionRepository
{
    Task<List<ExamCollection>> GetActiveByOwnerAsync(long ownerId, CancellationToken cancellationToken = default);

    Task<ExamCollection?> GetByIdForOwnerAsync(long id, long ownerId, bool includeItems = false, CancellationToken cancellationToken = default);

    Task<List<Exam>> GetPublicExamsByIdsForOwnerAsync(long ownerId, List<long> examIds, CancellationToken cancellationToken = default);

    Task AddAsync(ExamCollection collection, CancellationToken cancellationToken = default);

    void RemoveItems(IEnumerable<ExamCollectionItem> items);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
