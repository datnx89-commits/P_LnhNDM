using ExamFlow.Web.Models.Requests.Lecturer;
using ExamFlow.Web.Models.Responses.Common;
using ExamFlow.Web.Models.Responses.Lecturer;
using ExamFlow.Web.Models.Responses.Student;
using ExamFlow.Web.Services.Interfaces;

namespace ExamFlow.Web.Services.Implementations;

/// <summary>
/// Service gọi các API dành cho Giảng viên (Dashboard, Thư mục, Đề thi, Mẫu in, Bộ đề, Thùng rác, Báo cáo).
/// </summary>
public class LecturerApiService : ILecturerApiService
{
    private readonly IApiClientService _apiClient;

    public LecturerApiService(IApiClientService apiClient)
    {
        _apiClient = apiClient;
    }

    // --- Dashboard & Thư mục ---

    public async Task<LecturerDashboardDto?> GetDashboardAsync()
    {
        return await _apiClient.GetAsync<LecturerDashboardDto>("/api/lecturer/dashboard");
    }

    public async Task<List<FolderDto>> GetFolderTreeAsync()
    {
        var folders = await _apiClient.GetAsync<List<FolderDto>>("/api/lecturer/folders/tree");
        return folders ?? new List<FolderDto>();
    }

    public async Task<FolderDto?> CreateFolderAsync(CreateFolderRequest request)
    {
        return await _apiClient.PostAsync<CreateFolderRequest, FolderDto>("/api/lecturer/folders", request);
    }

    public async Task<FolderDto?> PatchFolderAsync(int folderId, PatchFolderRequest request)
    {
        return await _apiClient.PatchAsync<PatchFolderRequest, FolderDto>($"/api/lecturer/folders/{folderId}", request);
    }

    public async Task PatchFolderVisibilityAsync(int folderId, VisibilityRequest request)
    {
        await _apiClient.PatchAsync<VisibilityRequest, object>($"/api/lecturer/folders/{folderId}/visibility", request);
    }

    public async Task SoftDeleteFolderAsync(int folderId)
    {
        await _apiClient.DeleteAsync($"/api/lecturer/folders/{folderId}");
    }

    // --- Bài kiểm tra (Exam) ---

    public async Task<PagedResultDto<ExamSummaryDto>?> GetExamsAsync(string? keyword = null, int? folderId = null, string? visibility = null, int page = 1, int pageSize = 20)
    {
        var endpoint = $"/api/lecturer/exams?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            endpoint += $"&q={Uri.EscapeDataString(keyword)}";
        }
        if (folderId.HasValue)
        {
            endpoint += $"&folderId={folderId.Value}";
        }
        if (!string.IsNullOrWhiteSpace(visibility))
        {
            endpoint += $"&visibility={Uri.EscapeDataString(visibility)}";
        }

        return await _apiClient.GetAsync<PagedResultDto<ExamSummaryDto>>(endpoint);
    }

    public async Task<ExamDetailDto?> CreateExamAsync(CreateExamRequest request)
    {
        return await _apiClient.PostAsync<CreateExamRequest, ExamDetailDto>("/api/lecturer/exams", request);
    }

    public async Task<ExamDetailDto?> ImportExamAsync(IFormFile file, string? title, int? folderId)
    {
        using var formData = new MultipartFormDataContent();
        await using var fileStream = file.OpenReadStream();
        formData.Add(new StreamContent(fileStream), "file", file.FileName);

        if (!string.IsNullOrWhiteSpace(title))
        {
            formData.Add(new StringContent(title), "title");
        }
        if (folderId.HasValue)
        {
            formData.Add(new StringContent(folderId.Value.ToString()), "folderId");
        }

        return await _apiClient.UploadFileAsync<ExamDetailDto>("/api/lecturer/exams/import", formData);
    }

    public async Task<ExamDetailDto?> GetExamAsync(int examId)
    {
        return await _apiClient.GetAsync<ExamDetailDto>($"/api/lecturer/exams/{examId}");
    }

    public async Task<ExamDetailDto?> UpdateExamAsync(int examId, CreateExamRequest request)
    {
        return await _apiClient.PutAsync<CreateExamRequest, ExamDetailDto>($"/api/lecturer/exams/{examId}", request);
    }

    public async Task PatchExamVisibilityAsync(int examId, VisibilityRequest request)
    {
        await _apiClient.PatchAsync<VisibilityRequest, object>($"/api/lecturer/exams/{examId}/visibility", request);
    }

    public async Task MoveExamAsync(int examId, MoveExamRequest request)
    {
        await _apiClient.PatchAsync<MoveExamRequest, object>($"/api/lecturer/exams/{examId}/move", request);
    }

    public async Task<ExamDetailDto?> CloneExamAsync(int examId)
    {
        return await _apiClient.PostAsync<object, ExamDetailDto>($"/api/lecturer/exams/{examId}/clone", new { });
    }

    public async Task SoftDeleteExamAsync(int examId)
    {
        await _apiClient.DeleteAsync($"/api/lecturer/exams/{examId}");
    }

    // --- Mẫu đầu đề & Bố cục in ---

    public async Task<List<HeaderTemplateDto>> GetHeaderTemplatesAsync()
    {
        var templates = await _apiClient.GetAsync<List<HeaderTemplateDto>>("/api/lecturer/header-templates");
        return templates ?? new List<HeaderTemplateDto>();
    }

    public async Task<HeaderTemplateDto?> CreateHeaderTemplateAsync(HeaderTemplateRequest request)
    {
        return await _apiClient.PostAsync<HeaderTemplateRequest, HeaderTemplateDto>("/api/lecturer/header-templates", request);
    }

    public async Task<HeaderTemplateDto?> UpdateHeaderTemplateAsync(int templateId, HeaderTemplateRequest request)
    {
        return await _apiClient.PutAsync<HeaderTemplateRequest, HeaderTemplateDto>($"/api/lecturer/header-templates/{templateId}", request);
    }

    public async Task DeleteHeaderTemplateAsync(int templateId)
    {
        await _apiClient.DeleteAsync($"/api/lecturer/header-templates/{templateId}");
    }

    public async Task<List<PrintPresetDto>> GetPrintPresetsAsync()
    {
        var presets = await _apiClient.GetAsync<List<PrintPresetDto>>("/api/lecturer/print-layout-presets");
        return presets ?? new List<PrintPresetDto>();
    }

    public async Task<PrintPresetDto?> CreatePrintPresetAsync(PrintPresetRequest request)
    {
        return await _apiClient.PostAsync<PrintPresetRequest, PrintPresetDto>("/api/lecturer/print-layout-presets", request);
    }

    public async Task<PrintPresetDto?> UpdatePrintPresetAsync(int presetId, PrintPresetRequest request)
    {
        return await _apiClient.PutAsync<PrintPresetRequest, PrintPresetDto>($"/api/lecturer/print-layout-presets/{presetId}", request);
    }

    public async Task DeletePrintPresetAsync(int presetId)
    {
        await _apiClient.DeleteAsync($"/api/lecturer/print-layout-presets/{presetId}");
    }

    // --- Bộ đề (Collections) ---

    public async Task<List<CollectionDto>> GetCollectionsAsync()
    {
        var collections = await _apiClient.GetAsync<List<CollectionDto>>("/api/lecturer/collections");
        return collections ?? new List<CollectionDto>();
    }

    public async Task<CollectionDto?> CreateCollectionAsync(CollectionRequest request)
    {
        return await _apiClient.PostAsync<CollectionRequest, CollectionDto>("/api/lecturer/collections", request);
    }

    public async Task<CollectionDto?> UpdateCollectionAsync(int collectionId, CollectionRequest request)
    {
        return await _apiClient.PutAsync<CollectionRequest, CollectionDto>($"/api/lecturer/collections/{collectionId}", request);
    }

    public async Task DeleteCollectionAsync(int collectionId)
    {
        await _apiClient.DeleteAsync($"/api/lecturer/collections/{collectionId}");
    }

    // --- Thùng rác & Báo cáo lỗi ---

    public async Task<TrashResponseDto?> GetTrashAsync()
    {
        return await _apiClient.GetAsync<TrashResponseDto>("/api/lecturer/trash");
    }

    public async Task RestoreTrashAsync(TrashTargetRequest request)
    {
        await _apiClient.PostNoResultAsync("/api/lecturer/trash/restore", request);
    }

    public async Task PermanentDeleteTrashAsync(TrashTargetRequest request)
    {
        await _apiClient.DeleteWithBodyAsync("/api/lecturer/trash/permanent", request);
    }

    public async Task<PagedResultDto<ErrorReportDto>?> GetErrorReportsAsync(int page = 1, int pageSize = 20)
    {
        var endpoint = $"/api/lecturer/error-reports?page={page}&pageSize={pageSize}";
        return await _apiClient.GetAsync<PagedResultDto<ErrorReportDto>>(endpoint);
    }

    public async Task<ErrorReportDto?> ResolveErrorReportAsync(int reportId, ResolveReportRequest request)
    {
        return await _apiClient.PatchAsync<ResolveReportRequest, ErrorReportDto>($"/api/lecturer/error-reports/{reportId}", request);
    }
}
