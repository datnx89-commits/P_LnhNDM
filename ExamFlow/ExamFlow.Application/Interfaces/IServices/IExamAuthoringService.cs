using ExamFlow.Application.DTOs.Lecturer;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IExamAuthoringService
{
    Task<List<AuthoringFolderOptionDto>> GetAuthoringFoldersAsync(long lecturerId, CancellationToken cancellationToken = default);
    Task<ExamAuthoringResponseDto> GetExamForAuthoringAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);
    ParsePreviewResponseDto ParsePreview(ParsePreviewRequestDto request);
    NormalizeTextResponseDto NormalizeText(ParsePreviewRequestDto request);
    SyntaxRulesResponseDto GetSyntaxRules();
    ExportedFileResultDto GenerateSampleTemplate(string format, int questionCount, bool includeExplanation);

    Task<ExamAuthoringResponseDto> CreateExamAsync(long lecturerId, CreateExamRequestDto request, CancellationToken cancellationToken = default);
    Task<ExamAuthoringResponseDto> ImportExamAsync(long lecturerId, Stream fileStream, string fileName, long fileSizeBytes, long folderId, string? title, string? materialType, string? defaultPaperSize, long? headerTemplateId, long? printLayoutPresetId, CancellationToken cancellationToken = default);
    Task<ExamAuthoringResponseDto> AppendImportQuestionsAsync(long lecturerId, long examId, Stream fileStream, string fileName, long fileSizeBytes, CancellationToken cancellationToken = default);
    Task<ExamAuthoringResponseDto> UpdateExamAsync(long lecturerId, long examId, UpdateExamRequestDto request, CancellationToken cancellationToken = default);
    Task<ExamAuthoringResponseDto> UpdatePrintConfigAsync(long lecturerId, long examId, UpdateExamPrintConfigRequestDto request, CancellationToken cancellationToken = default);
    Task<ExamAuthoringResponseDto> SyncRawTextFromQuestionsAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);
    Task<ExamAuthoringSummaryDto> GetAuthoringSummaryAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);
    Task<ExamQualityCheckResponseDto> RunQualityCheckAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);

    // Question Studio (L-03B)
    Task<List<QuestionItemDto>> GetExamQuestionsAsync(long lecturerId, long examId, string? q, string? type, bool? hasAnswer, bool? hasExplanation, CancellationToken cancellationToken = default);
    Task<QuestionItemDto> AddQuestionAsync(long lecturerId, long examId, SaveQuestionRequestDto request, CancellationToken cancellationToken = default);
    Task<QuestionItemDto> UpdateQuestionAsync(long lecturerId, long examId, long questionId, SaveQuestionRequestDto request, CancellationToken cancellationToken = default);
    Task DeleteQuestionAsync(long lecturerId, long examId, long questionId, CancellationToken cancellationToken = default);
    Task<QuestionItemDto> DuplicateQuestionAsync(long lecturerId, long examId, long questionId, CancellationToken cancellationToken = default);
    Task<List<QuestionItemDto>> ReorderQuestionsAsync(long lecturerId, long examId, ReorderQuestionsRequestDto request, CancellationToken cancellationToken = default);
    Task<QuestionItemDto> UpdateQuestionAnswerKeyAsync(long lecturerId, long examId, long questionId, UpdateQuestionAnswerKeyRequestDto request, CancellationToken cancellationToken = default);
    Task<QuestionItemDto> UpdateQuestionTypeAsync(long lecturerId, long examId, long questionId, UpdateQuestionTypeRequestDto request, CancellationToken cancellationToken = default);
    Task<List<QuestionItemDto>> RelabelAllOptionsAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);
    Task<int> BulkDeleteQuestionsAsync(long lecturerId, long examId, BulkDeleteQuestionsRequestDto request, CancellationToken cancellationToken = default);

    // Publish & Variant Center (L-03C)
    Task<List<VariantPreviewItemDto>> PreviewVariantsAsync(long lecturerId, long examId, VariantPreviewRequestDto request, CancellationToken cancellationToken = default);
    Task<List<VariantBalanceReportDto>> GetVariantBalanceReportAsync(long lecturerId, long examId, VariantPreviewRequestDto request, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportExamPdfAsync(long lecturerId, long examId, ExportExamPdfRequestDto request, string publicShareBaseUrl, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportAnswerKeyPdfAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportMultiVariantKeyPdfAsync(long lecturerId, long examId, VariantPreviewRequestDto request, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportExamTxtAsync(long lecturerId, long examId, bool includeAnswers, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportExamDocxAsync(long lecturerId, long examId, bool includeAnswers, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportAnswerKeyCsvAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportBundleZipAsync(long lecturerId, long examId, ExportExamPdfRequestDto request, string publicShareBaseUrl, CancellationToken cancellationToken = default);

    // Share Links & QR Manager (L-08)
    Task<List<ShareLinkItemDto>> GetShareLinksAsync(long lecturerId, string? q, string? type, string? visibility, bool? qrOnPrint, CancellationToken cancellationToken = default);
    Task<ShareExamResponseDto> ConfigureShareAsync(long lecturerId, long examId, ShareExamRequestDto request, string publicShareBaseUrl, CancellationToken cancellationToken = default);
    Task<ShareExamResponseDto> RegenerateShareSlugAsync(long lecturerId, long examId, string publicShareBaseUrl, CancellationToken cancellationToken = default);
    Task RevokeShareAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);
    Task<ShareExamResponseDto> ToggleQrOnPrintAsync(long lecturerId, long examId, bool qrEnabledOnPrint, string publicShareBaseUrl, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportShareQrPngAsync(long lecturerId, long examId, string publicShareBaseUrl, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportShareQrPosterPdfAsync(long lecturerId, long examId, string publicShareBaseUrl, CancellationToken cancellationToken = default);
}
