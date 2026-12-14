namespace ExamFlow.Application.DTOs.Lecturer;

public class LecturerDashboardResponseDto
{
    public int TotalFolders { get; set; }

    public int TotalExams { get; set; }

    public int PublicExams { get; set; }

    public int PendingReportsCount { get; set; }

    public List<SubjectDistributionDto> SubjectDistribution { get; set; } = new();

    public List<PendingErrorReportSummaryDto> PendingReports { get; set; } = new();

    public List<RecentExamDto> RecentExams { get; set; } = new();
}
