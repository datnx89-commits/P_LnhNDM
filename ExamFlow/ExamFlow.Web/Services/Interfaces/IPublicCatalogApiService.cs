using ExamFlow.Web.Models.Responses.Catalog;

namespace ExamFlow.Web.Services.Interfaces;

public interface IPublicCatalogApiService
{
    Task<List<SubjectDto>> GetSubjectsAsync();
    Task<List<GradeLevelDto>> GetGradeLevelsAsync();
    Task<ShareResolutionDto?> ResolveShareAsync(string shareSlug);
}
