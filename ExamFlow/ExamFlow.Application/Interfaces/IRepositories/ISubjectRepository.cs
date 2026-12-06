using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface ISubjectRepository
{
    Task<List<Subject>> GetAllAsync(CancellationToken cancellationToken = default);
}
