using ExamFlow.Application.DTOs.Catalog;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;

namespace ExamFlow.Infrastructure.Implement.Services;

public class CatalogService : ICatalogService
{
    private readonly ICatalogRepository _catalogRepository;

    public CatalogService(ICatalogRepository catalogRepository)
    {
        _catalogRepository = catalogRepository;
    }

    public async Task<CatalogMetadataResponseDto> GetMetadataAsync(CancellationToken cancellationToken = default)
    {
        var subjects = await _catalogRepository.GetActiveSubjectsAsync(cancellationToken);
        var gradeLevels = await _catalogRepository.GetActiveGradeLevelsAsync(cancellationToken);

        return new CatalogMetadataResponseDto
        {
            Subjects = subjects.Select(s => new SubjectDto
            {
                Id = s.Id,
                Code = s.Code,
                Name = s.Name
            }).ToList(),
            GradeLevels = gradeLevels.Select(g => new GradeLevelDto
            {
                Id = g.Id,
                Name = g.Name,
                SortOrder = g.SortOrder
            }).ToList()
        };
    }
}
