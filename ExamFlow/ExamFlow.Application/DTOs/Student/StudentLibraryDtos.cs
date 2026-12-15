using ExamFlow.Application.Common;

namespace ExamFlow.Application.DTOs.Student;

public sealed record StudentExamSummaryDto(
    long Id,
    string Title,
    string MaterialType,
    string DefaultPaperSize,
    string AnswerVisibility,
    bool HasAnswerKey,
    int QuestionCount,
    long SubjectId,
    string SubjectName,
    long? GradeLevelId,
    string? GradeLevelName,
    long LecturerId,
    string LecturerName,
    bool IsBookmarked,
    int MyAttemptCount,
    DateTime UpdatedAt);

public sealed record StudentCollectionSummaryDto(
    long Id,
    string Title,
    string? Description,
    long? SubjectId,
    string? SubjectName,
    long? GradeLevelId,
    string? GradeLevelName,
    int ExamCount,
    DateTime UpdatedAt);

public sealed record StudentCollectionDetailDto(
    StudentCollectionSummaryDto Collection,
    IReadOnlyList<StudentExamSummaryDto> Exams);

public sealed record StudentExamDetailDto(
    StudentExamSummaryDto Exam, IReadOnlyList<StudentQuestionDto> Questions);

public sealed record StudentLibraryFacetDto(long Id, string Name);

public sealed record StudentLibraryMetaDto(
    IReadOnlyList<StudentLibraryFacetDto> Subjects,
    IReadOnlyList<StudentLibraryFacetDto> GradeLevels);

public sealed class StudentLibraryQueryDto
{
    public long? SubjectId { get; set; }
    public long? GradeLevelId { get; set; }
    public bool? HasAnswerKey { get; set; }
    public string? Q { get; set; }
    public string? LecturerName { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
