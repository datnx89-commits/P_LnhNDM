namespace ExamFlow.Application.DTOs.Share;

public class SharedCollectionExamItemDto
{
    public long ExamId { get; set; }

    public string Title { get; set; } = string.Empty;

    public int QuestionCount { get; set; }

    public string AnswerVisibility { get; set; } = "NONE";

    public bool HasAnswerKey { get; set; }

    public int ItemOrder { get; set; }
}
