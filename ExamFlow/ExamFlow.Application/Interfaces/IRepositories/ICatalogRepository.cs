using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface ICatalogRepository
{
    Task<List<Subject>> GetActiveSubjectsAsync(CancellationToken cancellationToken = default);
    Task<List<GradeLevel>> GetActiveGradeLevelsAsync(CancellationToken cancellationToken = default);
}
