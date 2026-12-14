using ExamFlow.Application.DTOs.Lecturer;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IPrintTemplateService
{
    Task<List<HeaderTemplateDto>> GetHeaderTemplatesAsync(long lecturerId, CancellationToken cancellationToken = default);

    Task<HeaderTemplateDto> CreateHeaderTemplateAsync(long lecturerId, SaveHeaderTemplateRequestDto request, CancellationToken cancellationToken = default);

    Task<HeaderTemplateDto> UpdateHeaderTemplateAsync(long lecturerId, long id, SaveHeaderTemplateRequestDto request, CancellationToken cancellationToken = default);

    Task DeleteHeaderTemplateAsync(long lecturerId, long id, CancellationToken cancellationToken = default);

    Task<List<PrintLayoutPresetDto>> GetPrintLayoutPresetsAsync(long lecturerId, CancellationToken cancellationToken = default);

    Task<PrintLayoutPresetDto> CreatePrintLayoutPresetAsync(long lecturerId, SavePrintLayoutPresetRequestDto request, CancellationToken cancellationToken = default);

    Task<PrintLayoutPresetDto> UpdatePrintLayoutPresetAsync(long lecturerId, long id, SavePrintLayoutPresetRequestDto request, CancellationToken cancellationToken = default);

    Task DeletePrintLayoutPresetAsync(long lecturerId, long id, CancellationToken cancellationToken = default);

    Task<ExportedFileResultDto> ExportAnswerSheetPdfAsync(long lecturerId, ExportAnswerSheetPdfRequestDto request, CancellationToken cancellationToken = default);
}
