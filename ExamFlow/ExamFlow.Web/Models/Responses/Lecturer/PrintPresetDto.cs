namespace ExamFlow.Web.Models.Responses.Lecturer;

public class PrintPresetDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string PaperSize { get; set; } = string.Empty;
    public int Columns { get; set; }
    public int FontSize { get; set; }
    public bool ShowAnswerKey { get; set; }
}
