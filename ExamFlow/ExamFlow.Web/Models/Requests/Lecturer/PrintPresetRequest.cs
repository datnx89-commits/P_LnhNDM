namespace ExamFlow.Web.Models.Requests.Lecturer;

public class PrintPresetRequest
{
    public string Name { get; set; } = string.Empty;
    public string PaperSize { get; set; } = string.Empty;
    public int Columns { get; set; }
    public int FontSize { get; set; }
    public bool ShowAnswerKey { get; set; }
}
