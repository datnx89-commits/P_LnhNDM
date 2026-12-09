namespace ExamFlow.Web.Models.Responses.Student;

public class AttemptResultDto
{
    public int AttemptId { get; set; }
    public int ExamId { get; set; }
    public string ExamTitle { get; set; } = string.Empty;
    public string AttemptMode { get; set; } = string.Empty;
    public decimal? Score { get; set; }
    public int CorrectCount { get; set; }
    public int TotalQuestions { get; set; }
    public DateTime? SubmittedAt { get; set; }
}
