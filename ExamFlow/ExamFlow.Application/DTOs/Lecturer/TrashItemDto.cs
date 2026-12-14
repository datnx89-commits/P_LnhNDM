namespace ExamFlow.Application.DTOs.Lecturer;

public class TrashItemDto
{
    public long Id { get; set; }

    public string ItemType { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public DateTime DeletedAt { get; set; }

    public int DaysLeft { get; set; }
}
