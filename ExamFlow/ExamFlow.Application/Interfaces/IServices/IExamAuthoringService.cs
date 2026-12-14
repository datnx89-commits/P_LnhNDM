using ExamFlow.Application.DTOs.Lecturer;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IExamAuthoringService
{
    Task<List<AuthoringFolderOptionDto>> GetAuthoringFoldersAsync(long lecturerId, CancellationToken cancellationToken = default);

    Task<ExamAuthoringResponseDto> GetExamForAuthoringAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);

    ParsePreviewResponseDto ParsePreview(ParsePreviewRequestDto request);

    Task<ExamAuthoringResponseDto> CreateExamAsync(long lecturerId, CreateExamRequestDto request, CancellationToken cancellationToken = default);

    Task<ExamAuthoringResponseDto> ImportExamAsync(
        long lecturerId,
        Stream fileStream,
        string fileName,
        long fileSizeBytes,
        long folderId,
        string? title,
        string? materialType,
        string? defaultPaperSize,
        long? headerTemplateId,
        long? printLayoutPresetId,
        CancellationToken cancellationToken = default);

    Task<ExamAuthoringResponseDto> UpdateExamAsync(long lecturerId, long examId, UpdateExamRequestDto request, CancellationToken cancellationToken = default);

    Task<ExportedFileResultDto> ExportExamPdfAsync(
        long lecturerId,
        long examId,
        ExportExamPdfRequestDto request,
        string publicShareBaseUrl,
        CancellationToken cancellationToken = default);

    Task<ShareExamResponseDto> ConfigureShareAsync(
        long lecturerId,
        long examId,
        ShareExamRequestDto request,
        string publicShareBaseUrl,
        CancellationToken cancellationToken = default);
}
