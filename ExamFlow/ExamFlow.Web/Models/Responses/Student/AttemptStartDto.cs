using ExamFlow.Web.Models.Responses.Lecturer;

namespace ExamFlow.Web.Models.Responses.Student;

public class AttemptStartDto
{
    public int AttemptId { get; set; }
    public int ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public DateTime StartedAt { get; set; }
    public List<ExamQuestionDto> Questions { get; set; } = new();
}
