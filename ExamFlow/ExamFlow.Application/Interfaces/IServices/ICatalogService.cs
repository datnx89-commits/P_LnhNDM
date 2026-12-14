using ExamFlow.Application.DTOs.Catalog;

namespace ExamFlow.Application.Interfaces.IServices;

public interface ICatalogService
{
    Task<CatalogMetadataDto> GetMetadataAsync(CancellationToken cancellationToken = default);
}
