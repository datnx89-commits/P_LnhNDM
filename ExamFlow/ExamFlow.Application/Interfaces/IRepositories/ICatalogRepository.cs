using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface ICatalogRepository
{
    Task<List<Subject>> GetVisibleSubjectsAsync(CancellationToken cancellationToken = default);

    Task<List<GradeLevel>> GetVisibleGradeLevelsAsync(CancellationToken cancellationToken = default);

    Task<Subject?> GetVisibleSubjectByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<GradeLevel?> GetVisibleGradeLevelByIdAsync(long id, CancellationToken cancellationToken = default);
}
