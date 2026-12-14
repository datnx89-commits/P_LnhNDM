using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IPrintLayoutPresetRepository
{
    Task<List<PrintLayoutPreset>> GetByOwnerAsync(long ownerId, CancellationToken cancellationToken = default);

    Task<PrintLayoutPreset?> GetByIdAsync(long id, bool asNoTracking, CancellationToken cancellationToken = default);

    Task<PrintLayoutPreset> SaveAsync(PrintLayoutPreset preset, bool clearOtherDefaults, CancellationToken cancellationToken = default);

    Task DeleteAndUnlinkExamsAsync(PrintLayoutPreset preset, CancellationToken cancellationToken = default);
}
