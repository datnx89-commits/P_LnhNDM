using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IExamTextParserService
{
    ParsePreviewResponseDto ParseRawText(string rawSourceText);
    NormalizeTextResponseDto NormalizeRawText(string rawSourceText);
    string SerializeQuestionsToRawText(IEnumerable<ExamQuestion> questions);
    Task<string> ExtractTextFromFileAsync(Stream fileStream, string fileName, CancellationToken cancellationToken = default);
    byte[] BuildDocxBytesFromText(string title, string textContent);
    string BuildSampleText(int questionCount, bool includeExplanation);
}
