namespace ExamFlow.Application.DTOs.Lecturer;

public class ExportedFileResultDto
{
    public byte[] Content { get; set; } = Array.Empty<byte>();

    public string ContentType { get; set; } = "application/pdf";

    public string FileName { get; set; } = "export.pdf";
}
