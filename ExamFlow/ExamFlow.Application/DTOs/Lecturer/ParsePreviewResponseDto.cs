namespace ExamFlow.Application.DTOs.Lecturer;

public class ParsePreviewResponseDto
{
    public int QuestionCount { get; set; }

    public bool HasAnswerKey { get; set; }

    public bool IsValid { get; set; }

    public List<string> Warnings { get; set; } = new();

    public List<ParsedQuestionDto> Questions { get; set; } = new();
}
