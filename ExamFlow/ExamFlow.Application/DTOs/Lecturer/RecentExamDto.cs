namespace ExamFlow.Application.DTOs.Lecturer;

public class RecentExamDto
{
    public long Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string FolderPath { get; set; } = string.Empty;

    public int QuestionCount { get; set; }

    public string Visibility { get; set; } = string.Empty;

    public string AnswerVisibility { get; set; } = string.Empty;

    public DateTime UpdatedAt { get; set; }
}
