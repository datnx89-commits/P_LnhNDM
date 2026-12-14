using System.ComponentModel.DataAnnotations;

namespace ExamFlow.Application.DTOs.Student;

public sealed class StartStudentAttemptDto
{
    [Range(1, long.MaxValue)]
    public long ExamId { get; set; }

    public bool ShuffleQuestions { get; set; }
}

public sealed class StudentAnswerInputDto
{
    [Range(1, long.MaxValue)]
    public long QuestionId { get; set; }

    [Required]
    public List<long> SelectedOptionIds { get; set; } = [];
}

public sealed class SubmitStudentAttemptDto
{
    [Required]
    public List<StudentAnswerInputDto> Answers { get; set; } = [];
}

public sealed record StudentQuestionOptionDto(long Id, string Label, string Content);

public sealed record StudentQuestionDto(
    long Id, int Order, string QuestionType, string Content,
    IReadOnlyList<StudentQuestionOptionDto> Options);

public sealed record StudentAttemptStartedDto(
    long AttemptId, long ExamId, DateTime StartedAt,
    IReadOnlyList<StudentQuestionDto> Questions);

public sealed record StudentAttemptDraftDto(
    long AttemptId, long ExamId, DateTime StartedAt,
    IReadOnlyList<StudentQuestionDto> Questions,
    IReadOnlyList<StudentAnswerInputDto> Answers);

public sealed record StudentAnswerKeyItemDto(
    long QuestionId, IReadOnlyList<long> CorrectOptionIds, string? Explanation);

public sealed record StudentAnswerKeyDto(long ExamId, IReadOnlyList<StudentAnswerKeyItemDto> Answers);

public sealed record StudentQuestionResultDto(
    long QuestionId, IReadOnlyList<long> SelectedOptionIds,
    bool? IsCorrect, IReadOnlyList<long>? CorrectOptionIds, string? Explanation);

public sealed record StudentSubmissionDto(
    long AttemptId, long ExamId, string AttemptMode, string Status,
    int TotalQuestions, int? CorrectCount, decimal? ScorePercentage,
    DateTime SubmittedAt, IReadOnlyList<StudentQuestionResultDto> Questions);

public sealed class ExportStudentExamPdfDto
{
    [Required]
    public string PaperSize { get; set; } = "A4";

    public bool ShuffleQuestions { get; set; }
}
