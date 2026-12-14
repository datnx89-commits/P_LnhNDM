namespace ExamFlow.Application.DTOs.Lecturer;

public class QuestionAnalyticsDto
{
    public long QuestionId { get; set; }

    public int QuestionOrder { get; set; }

    public string Content { get; set; } = string.Empty;

    public int TotalAnswers { get; set; }

    public int WrongCount { get; set; }

    public double WrongRate { get; set; }
}
