using ExamFlow.Application.DTOs.Catalog;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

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
        List<Subject> subjects = await _catalogRepository.GetVisibleSubjectsAsync(cancellationToken);
        List<GradeLevel> gradeLevels = await _catalogRepository.GetVisibleGradeLevelsAsync(cancellationToken);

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
    private readonly IAdminCategoryRepository _categoryRepository;

    public CatalogService(IAdminCategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public Task<CatalogMetadataDto> GetMetadataAsync(CancellationToken cancellationToken = default)
    {
        return _categoryRepository.GetVisibleCatalogMetadataAsync(cancellationToken);
    }
}
