using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface ILecturerDashboardRepository
{
    Task<List<Folder>> GetActiveFoldersAsync(long ownerId, CancellationToken cancellationToken = default);

    Task<List<Exam>> GetActiveExamsAsync(long ownerId, CancellationToken cancellationToken = default);

    Task<List<ExamErrorReport>> GetPendingExamReportsAsync(long ownerId, CancellationToken cancellationToken = default);
}
