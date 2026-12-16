using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IExamPdfGeneratorService
{
    ExportedFileResultDto GenerateExamExport(Exam exam, HeaderTemplate? headerTemplate, PrintLayoutPreset? layoutPreset, ExportExamPdfRequestDto options, string? shareUrl);
    ExportedFileResultDto GenerateCleanPublicExamPdf(Exam exam);
    ExportedFileResultDto GenerateAnswerKeyPdf(Exam exam, HeaderTemplate? headerTemplate);
    ExportedFileResultDto GenerateMultiVariantKeyPdf(Exam exam, VariantPreviewRequestDto options);
    ExportedFileResultDto GenerateBundleZip(Exam exam, HeaderTemplate? headerTemplate, PrintLayoutPreset? layoutPreset, ExportExamPdfRequestDto options, string? shareUrl);
    ExportedFileResultDto GenerateAnswerSheetPdf(ExportAnswerSheetPdfRequestDto options, HeaderTemplate? headerTemplate);
    ExportedFileResultDto GenerateAnswerSheetKeyPdf(Exam exam, ExportOmrKeyRequestDto options, HeaderTemplate? headerTemplate);
    ExportedFileResultDto GenerateAnswerSheetBatchPdf(ExportOmrBatchRequestDto options, HeaderTemplate? headerTemplate);
    ExportedFileResultDto GenerateLayoutSamplePreviewPdf(PrintLayoutPreset preset, HeaderTemplate? headerTemplate);
    ExportedFileResultDto GenerateQrPosterPdf(string title, string shareUrl, byte[] qrBytes);
    List<VariantPreviewItemDto> BuildVariantPreviews(Exam exam, VariantPreviewRequestDto options);
    List<VariantBalanceReportDto> BuildVariantBalanceReports(Exam exam, VariantPreviewRequestDto options);
    byte[] GenerateQrPngBytes(string content);
}
