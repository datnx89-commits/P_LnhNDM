using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IExamPdfGeneratorService
{
    ExportedFileResultDto GenerateExamExport(
        Exam exam,
        HeaderTemplate? headerTemplate,
        PrintLayoutPreset? layoutPreset,
        ExportExamPdfRequestDto options,
        string? shareUrl);

    ExportedFileResultDto GenerateAnswerSheetPdf(
        ExportAnswerSheetPdfRequestDto options,
        HeaderTemplate? headerTemplate);

    byte[] GenerateQrPngBytes(string content);
}
