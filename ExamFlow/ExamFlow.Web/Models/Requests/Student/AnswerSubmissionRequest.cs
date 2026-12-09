namespace ExamFlow.Web.Models.Requests.Student;

public class AnswerSubmissionRequest
{
    public List<AttemptAnswerDto> Answers { get; set; } = new();
}
