namespace ExamFlow.Application.DTOs.Lecturer;

public class ShareExamResponseDto
{
    public long ExamId { get; set; }

    public string ShareSlug { get; set; } = string.Empty;

    public string SharePath { get; set; } = string.Empty;

    public bool QrEnabledOnPrint { get; set; }

    public string QrPngBase64 { get; set; } = string.Empty;
}
