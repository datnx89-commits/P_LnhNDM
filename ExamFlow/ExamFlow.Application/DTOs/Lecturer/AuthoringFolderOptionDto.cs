namespace ExamFlow.Application.DTOs.Lecturer;

public class AuthoringFolderOptionDto
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public byte Level { get; set; }

    public long? ParentId { get; set; }
}
