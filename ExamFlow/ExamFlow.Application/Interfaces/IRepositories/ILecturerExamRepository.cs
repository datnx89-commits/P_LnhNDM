using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface ILecturerExamRepository
{
    Task<List<Exam>> GetActiveByOwnerAsync(long ownerId, CancellationToken cancellationToken = default);

    Task<Exam?> GetByIdForOwnerAsync(long id, long ownerId, bool includeQuestions = false, CancellationToken cancellationToken = default);

    Task<List<Exam>> GetByIdsForOwnerAsync(List<long> ids, long ownerId, CancellationToken cancellationToken = default);

    Task<Dictionary<long, double>> GetAverageScoresByExamIdsAsync(List<long> examIds, CancellationToken cancellationToken = default);

    Task<List<AttemptAnswer>> GetSubmittedAnswersByExamIdAsync(long examId, CancellationToken cancellationToken = default);

    Task AddAsync(Exam exam, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
