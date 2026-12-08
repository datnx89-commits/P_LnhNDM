using ExamFlow.Application.DTOs;
using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Web.Models;

public class StudentLibraryViewModel
{
    public PublicExamFilterRequest Filter { get; set; } = new();
    public PagedResultDto<PublicExamSummaryDto> Exams { get; set; } = new();
    public List<SubjectDto> Subjects { get; set; } = new();
    public List<GradeLevelDto> GradeLevels { get; set; } = new();
    public List<StudentFolderDto> Folders { get; set; } = new();
    public int TotalBookmarkedCount { get; set; }
    public string? ApiError { get; set; }
}

public class StudentExamDetailViewModel
{
    public PublicExamDetailDto? Exam { get; set; }
    public CreateErrorReportRequest ReportForm { get; set; } = new();
    public string? UnavailableMessage { get; set; }
}

public class StudentBookmarksViewModel
{
    public List<PublicExamSummaryDto> Bookmarks { get; set; } = new();
    public List<SubjectDto> Subjects { get; set; } = new();
    public List<GradeLevelDto> GradeLevels { get; set; } = new();
    public long? SubjectId { get; set; }
    public long? GradeLevelId { get; set; }
    public string? Keyword { get; set; }
    public int TotalBookmarkedCount { get; set; }
    public string? ApiError { get; set; }
}
