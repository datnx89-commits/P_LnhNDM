namespace ExamFlow.Application.DTOs.Lecturer;

public class LecturerQuestionOptionDto
{
    public long Id { get; set; }

    public byte OptionOrder { get; set; }

    public string OptionLabel { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }
}
