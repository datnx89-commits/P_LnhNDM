namespace ExamFlow.Application.DTOs.Lecturer;

public class VariantPreviewRequestDto
{
    public bool ShuffleQuestions { get; set; } = true;
    public bool ShuffleOptions { get; set; } = true;
    public int VariantCount { get; set; } = 3;
}

public class VariantPreviewItemDto
{
    public string VariantCode { get; set; } = string.Empty;
    public List<VariantQuestionPreviewDto> Questions { get; set; } = new();
}

public class VariantQuestionPreviewDto
{
    public int DisplayOrder { get; set; }
    public int OriginalOrder { get; set; }
    public string Content { get; set; } = string.Empty;
    public string CorrectLabels { get; set; } = string.Empty;
    public List<ParsedOptionDto> Options { get; set; } = new();
}

public class VariantBalanceReportDto
{
    public string VariantCode { get; set; } = string.Empty;
    public Dictionary<string, int> LabelCounts { get; set; } = new();
    public int MaxConsecutiveSameLabel { get; set; }
}

public class SyntaxRuleItemDto
{
    public string Rule { get; set; } = string.Empty;
    public string Example { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class SyntaxRulesResponseDto
{
    public List<SyntaxRuleItemDto> Rules { get; set; } = new();
    public string SampleText { get; set; } = string.Empty;
}

public class TemplateUsageItemDto
{
    public long ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string DefaultPaperSize { get; set; } = "A4";
    public int QuestionCount { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class AnswerSheetExamOptionDto
{
    public long ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int QuestionCount { get; set; }
    public bool HasAnswerKey { get; set; }
    public string DefaultPaperSize { get; set; } = "A4";
}

public class ExportOmrKeyRequestDto
{
    public long ExamId { get; set; }
    public string PaperSize { get; set; } = "A4";
    public long? HeaderTemplateId { get; set; }
    public bool ShowIdBoxes { get; set; } = true;
}

public class ExportOmrBatchRequestDto
{
    public int QuestionCount { get; set; } = 40;
    public string PaperSize { get; set; } = "A4";
    public long? HeaderTemplateId { get; set; }
    public bool ShowIdBoxes { get; set; } = true;
    public int VariantCount { get; set; } = 4;
}

public class ShareLinkItemDto
{
    public string ResourceType { get; set; } = "EXAM";
    public long ResourceId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Visibility { get; set; } = "PRIVATE";
    public string AnswerVisibility { get; set; } = "NONE";
    public string? ShareSlug { get; set; }
    public string? SharePath { get; set; }
    public bool QrEnabledOnPrint { get; set; }
    public int QuestionCount { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class ToggleQrPrintRequestDto
{
    public bool QrEnabledOnPrint { get; set; }
}
