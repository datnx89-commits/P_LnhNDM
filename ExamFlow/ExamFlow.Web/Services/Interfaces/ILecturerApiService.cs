using ExamFlow.Web.Models.Requests.Lecturer;
using ExamFlow.Web.Models.Responses.Common;
using ExamFlow.Web.Models.Responses.Lecturer;
using ExamFlow.Web.Models.Responses.Student;

namespace ExamFlow.Web.Services.Interfaces;

public interface ILecturerApiService
{
    Task<LecturerDashboardDto?> GetDashboardAsync();
    Task<List<FolderDto>> GetFolderTreeAsync();
    Task<FolderDto?> CreateFolderAsync(CreateFolderRequest request);
    Task<FolderDto?> PatchFolderAsync(int folderId, PatchFolderRequest request);
    Task PatchFolderVisibilityAsync(int folderId, VisibilityRequest request);
    Task SoftDeleteFolderAsync(int folderId);

    Task<PagedResultDto<ExamSummaryDto>?> GetExamsAsync(string? keyword = null, int? folderId = null, string? visibility = null, int page = 1, int pageSize = 20);
    Task<ExamDetailDto?> CreateExamAsync(CreateExamRequest request);
    Task<ExamDetailDto?> ImportExamAsync(IFormFile file, string? title, int? folderId);
    Task<ExamDetailDto?> GetExamAsync(int examId);
    Task<ExamDetailDto?> UpdateExamAsync(int examId, CreateExamRequest request);
    Task PatchExamVisibilityAsync(int examId, VisibilityRequest request);
    Task MoveExamAsync(int examId, MoveExamRequest request);
    Task<ExamDetailDto?> CloneExamAsync(int examId);
    Task SoftDeleteExamAsync(int examId);

    Task<List<HeaderTemplateDto>> GetHeaderTemplatesAsync();
    Task<HeaderTemplateDto?> CreateHeaderTemplateAsync(HeaderTemplateRequest request);
    Task<HeaderTemplateDto?> UpdateHeaderTemplateAsync(int templateId, HeaderTemplateRequest request);
    Task DeleteHeaderTemplateAsync(int templateId);

    Task<List<PrintPresetDto>> GetPrintPresetsAsync();
    Task<PrintPresetDto?> CreatePrintPresetAsync(PrintPresetRequest request);
    Task<PrintPresetDto?> UpdatePrintPresetAsync(int presetId, PrintPresetRequest request);
    Task DeletePrintPresetAsync(int presetId);

    Task<List<CollectionDto>> GetCollectionsAsync();
    Task<CollectionDto?> CreateCollectionAsync(CollectionRequest request);
    Task<CollectionDto?> UpdateCollectionAsync(int collectionId, CollectionRequest request);
    Task DeleteCollectionAsync(int collectionId);

    Task<TrashResponseDto?> GetTrashAsync();
    Task RestoreTrashAsync(TrashTargetRequest request);
    Task PermanentDeleteTrashAsync(TrashTargetRequest request);

    Task<PagedResultDto<ErrorReportDto>?> GetErrorReportsAsync(int page = 1, int pageSize = 20);
    Task<ErrorReportDto?> ResolveErrorReportAsync(int reportId, ResolveReportRequest request);
}
