namespace ExamFlow.Application.DTOs.Admin;

public class AdminDashboardDto
{
    public int TotalLecturers { get; set; }

    public int TotalStudents { get; set; }

    public int TotalUsers { get; set; }

    public int TotalExams { get; set; }

    public int PublicExams { get; set; }

    public int PendingReports { get; set; }

    public List<AdminSubjectDistributionDto> SubjectDistribution { get; set; } = new();

    public List<AdminAuditLogDto> RecentAuditLogs { get; set; } = new();
}

public class AdminSubjectDistributionDto
{
    public long SubjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public int ExamCount { get; set; }
}
