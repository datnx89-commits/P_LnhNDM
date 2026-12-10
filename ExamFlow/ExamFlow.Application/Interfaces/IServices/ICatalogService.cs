using ExamFlow.Application.DTOs.Catalog;

namespace ExamFlow.Application.Interfaces.IServices;

public interface ICatalogService
{
    Task<CatalogMetadataResponseDto> GetMetadataAsync(CancellationToken cancellationToken = default);
}
