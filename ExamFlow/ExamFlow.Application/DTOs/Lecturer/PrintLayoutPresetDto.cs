namespace ExamFlow.Application.DTOs.Lecturer;

public class PrintLayoutPresetDto
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string PaperSize { get; set; } = "A4";

    public byte ColumnCount { get; set; } = 1;

    public decimal FontSize { get; set; } = 12.0m;

    public short MarginTopMm { get; set; } = 15;

    public short MarginBottomMm { get; set; } = 15;

    public short MarginLeftMm { get; set; } = 15;

    public short MarginRightMm { get; set; } = 15;

    public short AnswerSpaceLines { get; set; }

    public bool IsDefault { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
