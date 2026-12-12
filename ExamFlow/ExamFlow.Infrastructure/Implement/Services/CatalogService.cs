using ExamFlow.Application.DTOs.Catalog;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;

namespace ExamFlow.Infrastructure.Implement.Services;

public class CatalogService : ICatalogService
{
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
