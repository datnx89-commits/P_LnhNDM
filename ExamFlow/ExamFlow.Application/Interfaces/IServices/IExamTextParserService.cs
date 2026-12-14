using ExamFlow.Application.DTOs.Lecturer;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IExamTextParserService
{
    ParsePreviewResponseDto ParseRawText(string rawSourceText);

    Task<string> ExtractTextFromFileAsync(Stream fileStream, string fileName, CancellationToken cancellationToken = default);
}
