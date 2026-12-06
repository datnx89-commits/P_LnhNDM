using ExamFlow.Application.DTOs;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;

namespace ExamFlow.Infrastructure.Implement.Services;

public class SubjectService : ISubjectService
{
    private readonly ISubjectRepository _subjectRepository;

    public SubjectService(ISubjectRepository subjectRepository)
    {
        _subjectRepository = subjectRepository;
    }

    public async Task<List<SubjectDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var subjects = await _subjectRepository.GetAllAsync(cancellationToken);

        return subjects.Select(s => new SubjectDto
        {
            Id = s.Id,
            Code = s.Code,
            Name = s.Name,
            IsHidden = s.IsHidden
        }).ToList();
    }
}
