namespace ExamFlow.Web.Models.Requests.Student;

public class CreateErrorReportRequest
{
    public int ExamId { get; set; }
    public int? QuestionId { get; set; }
    public string Reason { get; set; } = string.Empty;
}
