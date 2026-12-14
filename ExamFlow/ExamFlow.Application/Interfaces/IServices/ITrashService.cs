using ExamFlow.Application.DTOs.Lecturer;

namespace ExamFlow.Application.Interfaces.IServices;

public interface ITrashService
{
    Task<List<TrashItemDto>> GetTrashAsync(long lecturerId, string? type, CancellationToken cancellationToken = default);

    Task RestoreAsync(long lecturerId, string type, long id, CancellationToken cancellationToken = default);

    Task PermanentDeleteAsync(long lecturerId, string type, long id, CancellationToken cancellationToken = default);
}
