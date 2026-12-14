namespace ExamFlow.Application.DTOs.Lecturer;

public class PublicExamStatDto
{
    public long Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string AnswerVisibility { get; set; } = string.Empty;

    public int PdfDownloadCount { get; set; }

    public int OnlineAttemptCount { get; set; }

    public double AverageScore { get; set; }
}
