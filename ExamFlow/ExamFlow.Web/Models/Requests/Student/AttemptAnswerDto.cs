namespace ExamFlow.Web.Models.Requests.Student;

public class AttemptAnswerDto
{
    public int QuestionId { get; set; }
    public List<int> SelectedOptionIds { get; set; } = new();
}
