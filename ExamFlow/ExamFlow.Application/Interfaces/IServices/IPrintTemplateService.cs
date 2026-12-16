using ExamFlow.Application.DTOs.Lecturer;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IPrintTemplateService
{
    Task<List<HeaderTemplateDto>> GetHeaderTemplatesAsync(long lecturerId, string? q = null, CancellationToken cancellationToken = default);
    Task<HeaderTemplateDto> CreateHeaderTemplateAsync(long lecturerId, SaveHeaderTemplateRequestDto request, CancellationToken cancellationToken = default);
    Task<HeaderTemplateDto> UpdateHeaderTemplateAsync(long lecturerId, long id, SaveHeaderTemplateRequestDto request, CancellationToken cancellationToken = default);
    Task<HeaderTemplateDto> SetDefaultHeaderTemplateAsync(long lecturerId, long id, CancellationToken cancellationToken = default);
    Task<HeaderTemplateDto> CloneHeaderTemplateAsync(long lecturerId, long id, CancellationToken cancellationToken = default);
    Task<List<TemplateUsageItemDto>> GetHeaderTemplateUsageAsync(long lecturerId, long id, CancellationToken cancellationToken = default);
    Task DeleteHeaderTemplateAsync(long lecturerId, long id, CancellationToken cancellationToken = default);

    Task<List<PrintLayoutPresetDto>> GetPrintLayoutPresetsAsync(long lecturerId, string? q = null, string? paperSize = null, byte? columnCount = null, CancellationToken cancellationToken = default);
    Task<PrintLayoutPresetDto> CreatePrintLayoutPresetAsync(long lecturerId, SavePrintLayoutPresetRequestDto request, CancellationToken cancellationToken = default);
    Task<PrintLayoutPresetDto> UpdatePrintLayoutPresetAsync(long lecturerId, long id, SavePrintLayoutPresetRequestDto request, CancellationToken cancellationToken = default);
    Task<PrintLayoutPresetDto> SetDefaultPrintLayoutPresetAsync(long lecturerId, long id, CancellationToken cancellationToken = default);
    Task<PrintLayoutPresetDto> ClonePrintLayoutPresetAsync(long lecturerId, long id, CancellationToken cancellationToken = default);
    Task<List<TemplateUsageItemDto>> GetPrintLayoutPresetUsageAsync(long lecturerId, long id, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> PreviewPrintLayoutPresetPdfAsync(long lecturerId, long id, long? headerTemplateId, CancellationToken cancellationToken = default);
    Task DeletePrintLayoutPresetAsync(long lecturerId, long id, CancellationToken cancellationToken = default);

    Task<List<AnswerSheetExamOptionDto>> GetAnswerSheetExamsAsync(long lecturerId, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportAnswerSheetPdfAsync(long lecturerId, ExportAnswerSheetPdfRequestDto request, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportAnswerSheetKeyPdfAsync(long lecturerId, ExportOmrKeyRequestDto request, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportAnswerSheetBatchPdfAsync(long lecturerId, ExportOmrBatchRequestDto request, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportAnswerSheetKeyCsvAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);
}
