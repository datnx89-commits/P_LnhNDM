namespace ExamFlow.Web.Models.Responses.Student;

public class StudentDashboardDto
{
    public int PublicExamsCount { get; set; }
    public int CompletedAttempts { get; set; }
    public decimal AverageScore { get; set; }
    public int BookmarkCount { get; set; }
}
