namespace ExamFlow.Web.Models.Requests.Lecturer;

public class ShuffleExamRequest
{
    public int VariantCount { get; set; }
    public bool ShuffleQuestions { get; set; }
    public bool ShuffleOptions { get; set; }
}
