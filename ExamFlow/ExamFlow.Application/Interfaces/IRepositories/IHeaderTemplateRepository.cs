using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IHeaderTemplateRepository
{
    Task<List<HeaderTemplate>> GetByOwnerAsync(long ownerId, CancellationToken cancellationToken = default);

    Task<HeaderTemplate?> GetByIdAsync(long id, bool asNoTracking, CancellationToken cancellationToken = default);

    Task<HeaderTemplate> SaveAsync(HeaderTemplate template, bool clearOtherDefaults, CancellationToken cancellationToken = default);

    Task DeleteAndUnlinkExamsAsync(HeaderTemplate template, CancellationToken cancellationToken = default);
}
