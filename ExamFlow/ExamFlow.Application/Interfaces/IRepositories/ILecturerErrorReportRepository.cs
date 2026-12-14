using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface ILecturerErrorReportRepository
{
    Task<List<ExamErrorReport>> GetByLecturerAsync(
        long lecturerId,
        string? status,
        long? examId,
        CancellationToken cancellationToken = default);

    Task<ExamErrorReport?> GetByIdForLecturerAsync(long reportId, long lecturerId, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
