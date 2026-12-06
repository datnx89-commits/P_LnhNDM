using ExamFlow.Application.DTOs;

namespace ExamFlow.Application.Interfaces.IServices;

public interface ISubjectService
{
    Task<List<SubjectDto>> GetAllAsync(CancellationToken cancellationToken = default);
}
