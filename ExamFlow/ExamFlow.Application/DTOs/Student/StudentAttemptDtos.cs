namespace ExamFlow.Application.DTOs.Student;

public sealed record StudentAttemptSummaryDto(
    long AttemptId, long ExamId, string ExamTitle, string AttemptMode,
    string Status, int TotalQuestions, int? CorrectCount, decimal? ScorePercentage,
    DateTime StartedAt, DateTime? SubmittedAt);

public sealed record StudentAttemptAnswerDto(
    long QuestionId, IReadOnlyList<long> SelectedOptionIds, bool? IsCorrect);

public sealed record StudentAttemptDetailDto(
    StudentAttemptSummaryDto Attempt, IReadOnlyList<long> QuestionOrder,
    IReadOnlyList<StudentAttemptAnswerDto> Answers);

public sealed record StudentDashboardDto(
    int CompletedAttempts, decimal? AverageScore,
    IReadOnlyList<StudentAttemptSummaryDto> RecentAttempts,
    IReadOnlyList<StudentExamSummaryDto> RecentBookmarks);

public sealed record StudentSubjectStatsDto(
    long SubjectId, string SubjectName, int GradedAttempts,
    int CorrectAnswers, int TotalQuestions, decimal CorrectRate,
    decimal AverageScore);
