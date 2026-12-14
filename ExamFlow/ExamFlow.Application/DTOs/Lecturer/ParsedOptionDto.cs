namespace ExamFlow.Application.DTOs.Lecturer;

public class ParsedOptionDto
{
    public byte OptionOrder { get; set; }

    public string OptionLabel { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }
}
