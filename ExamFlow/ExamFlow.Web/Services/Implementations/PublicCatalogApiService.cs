using ExamFlow.Web.Models.Responses.Catalog;
using ExamFlow.Web.Services.Interfaces;

namespace ExamFlow.Web.Services.Implementations;

/// <summary>
/// Service gọi các API danh mục dùng chung (Môn học chuẩn, Khối lớp chuẩn, Link/QR chia sẻ).
/// </summary>
public class PublicCatalogApiService : IPublicCatalogApiService
{
    private readonly IApiClientService _apiClient;

    public PublicCatalogApiService(IApiClientService apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<List<SubjectDto>> GetSubjectsAsync()
    {
        var subjects = await _apiClient.GetAsync<List<SubjectDto>>("/api/subjects");
        return subjects ?? new List<SubjectDto>();
    }

    public async Task<List<GradeLevelDto>> GetGradeLevelsAsync()
    {
        var gradeLevels = await _apiClient.GetAsync<List<GradeLevelDto>>("/api/grade-levels");
        return gradeLevels ?? new List<GradeLevelDto>();
    }

    public async Task<ShareResolutionDto?> ResolveShareAsync(string shareSlug)
    {
        var endpoint = $"/api/share/{Uri.EscapeDataString(shareSlug)}";
        return await _apiClient.GetAsync<ShareResolutionDto>(endpoint);
    }
}
