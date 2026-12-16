namespace ExamFlow.Application.DTOs.Lecturer;

public class QuestionItemDto
{
    public long Id { get; set; }
    public int QuestionOrder { get; set; }
    public string QuestionType { get; set; } = "SINGLE_CHOICE";
    public string Content { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public bool HasCorrectAnswer { get; set; }
    public List<QuestionOptionItemDto> Options { get; set; } = new();
}

public class QuestionOptionItemDto
{
    public long Id { get; set; }
    public byte OptionOrder { get; set; }
    public string OptionLabel { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}

public class SaveQuestionRequestDto
{
    public string QuestionType { get; set; } = "SINGLE_CHOICE";
    public string Content { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public List<ParsedOptionDto> Options { get; set; } = new();
}

public class ReorderQuestionsRequestDto
{
    public List<long> OrderedQuestionIds { get; set; } = new();
}

public class UpdateQuestionAnswerKeyRequestDto
{
    public List<long> CorrectOptionIds { get; set; } = new();
    public string? Explanation { get; set; }
}

public class UpdateQuestionTypeRequestDto
{
    public string QuestionType { get; set; } = "SINGLE_CHOICE";
}

public class BulkDeleteQuestionsRequestDto
{
    public List<long> QuestionIds { get; set; } = new();
}

public class UpdateExamPrintConfigRequestDto
{
    public string DefaultPaperSize { get; set; } = "A4";
    public long? HeaderTemplateId { get; set; }
    public long? PrintLayoutPresetId { get; set; }
}

public class NormalizeTextResponseDto
{
    public string NormalizedText { get; set; } = string.Empty;
    public int QuestionCount { get; set; }
    public List<string> ChangesApplied { get; set; } = new();
}

public class ExamQualityCheckResponseDto
{
    public long ExamId { get; set; }
    public int TotalQuestions { get; set; }
    public int QuestionsWithAnswer { get; set; }
    public int QuestionsWithExplanation { get; set; }
    public bool IsReadyToPublish { get; set; }
    public List<string> Issues { get; set; } = new();
    public List<string> Suggestions { get; set; } = new();
}

public class ExamAuthoringSummaryDto
{
    public long ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int TotalQuestions { get; set; }
    public int SingleChoiceCount { get; set; }
    public int MultipleChoiceCount { get; set; }
    public int TextOnlyCount { get; set; }
    public int AnsweredCount { get; set; }
    public int ExplainedCount { get; set; }
    public Dictionary<string, int> AnswerDistribution { get; set; } = new();
}
