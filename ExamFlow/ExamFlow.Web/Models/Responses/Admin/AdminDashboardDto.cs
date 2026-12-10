namespace ExamFlow.Web.Models.Responses.Admin;

public class AdminDashboardDto
{
    public int TotalUsers { get; set; }
    public int TotalExams { get; set; }
    public int PublicExams { get; set; }
    public int OpenReports { get; set; }
}
