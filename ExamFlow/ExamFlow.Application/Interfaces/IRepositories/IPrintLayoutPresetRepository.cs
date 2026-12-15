using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IPrintLayoutPresetRepository
{
    Task<List<PrintLayoutPreset>> GetByOwnerAsync(long ownerId, string? q = null, string? paperSize = null, byte? columnCount = null, CancellationToken cancellationToken = default);
    Task<PrintLayoutPreset?> GetByIdAsync(long id, bool asNoTracking, CancellationToken cancellationToken = default);
    Task<List<Exam>> GetExamsUsingPresetAsync(long ownerId, long presetId, CancellationToken cancellationToken = default);
    Task<PrintLayoutPreset> SaveAsync(PrintLayoutPreset preset, bool clearOtherDefaults, CancellationToken cancellationToken = default);
    Task DeleteAndUnlinkExamsAsync(PrintLayoutPreset preset, CancellationToken cancellationToken = default);
}
