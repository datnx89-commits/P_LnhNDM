namespace ExamFlow.Web.Models.Responses.Lecturer;

public class LecturerDashboardDto
{
    public int TotalFolders { get; set; }
    public int TotalExams { get; set; }
    public int PublicExams { get; set; }
    public int OpenErrorReports { get; set; }
    public List<ExamSummaryDto> RecentExams { get; set; } = new();
}
