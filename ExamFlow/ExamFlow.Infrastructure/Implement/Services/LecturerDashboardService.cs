using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class LecturerDashboardService : ILecturerDashboardService
{
    private readonly ILecturerDashboardRepository _dashboardRepository;

    public LecturerDashboardService(ILecturerDashboardRepository dashboardRepository)
    {
        _dashboardRepository = dashboardRepository;
    }

    public async Task<LecturerDashboardResponseDto> GetDashboardAsync(long lecturerId, CancellationToken cancellationToken = default)
    {
        List<Folder> folders = await _dashboardRepository.GetActiveFoldersAsync(lecturerId, cancellationToken);
        List<Exam> exams = await _dashboardRepository.GetActiveExamsAsync(lecturerId, cancellationToken);
        List<ExamErrorReport> pendingReports = await _dashboardRepository.GetPendingExamReportsAsync(lecturerId, cancellationToken);

        Dictionary<long, Folder> folderMap = folders.ToDictionary(f => f.Id);

        List<RecentExamDto> recentExams = exams
            .OrderByDescending(e => e.UpdatedAt)
            .Take(5)
            .Select(e => new RecentExamDto
            {
                Id = e.Id,
                Title = e.Title,
                FolderPath = BuildFolderPath(e.FolderId, folderMap),
                QuestionCount = e.QuestionCount,
                Visibility = e.Visibility,
                AnswerVisibility = e.AnswerVisibility,
                UpdatedAt = e.UpdatedAt
            })
            .ToList();

        List<PendingErrorReportSummaryDto> reportItems = pendingReports
            .Take(5)
            .Select(r => new PendingErrorReportSummaryDto
            {
                Id = r.Id,
                ExamId = r.ExamId,
                ExamTitle = r.Exam?.Title ?? "Bài kiểm tra",
                Description = r.Description,
                CreatedAt = r.CreatedAt
            })
            .ToList();

        return new LecturerDashboardResponseDto
        {
            TotalFolders = folders.Count,
            TotalExams = exams.Count,
            PublicExams = exams.Count(e => e.Visibility == "PUBLIC"),
            PendingReportsCount = pendingReports.Count,
            SubjectDistribution = BuildSubjectDistribution(exams, folderMap),
            PendingReports = reportItems,
            RecentExams = recentExams
        };
    }

    // Ghép đường dẫn thư mục theo chiều từ gốc đến lá, ví dụ: "Toán học / Lớp 10A".
    private static string BuildFolderPath(long folderId, Dictionary<long, Folder> folderMap)
    {
        var names = new List<string>();
        long? currentId = folderId;

        while (currentId.HasValue && folderMap.TryGetValue(currentId.Value, out Folder? folder))
        {
            names.Add(folder.Name);
            currentId = folder.ParentId;
        }

        names.Reverse();
        return names.Count > 0 ? string.Join(" / ", names) : "Chưa phân loại";
    }

    private static List<SubjectDistributionDto> BuildSubjectDistribution(
        List<Exam> exams,
        Dictionary<long, Folder> folderMap)
    {
        var grouped = exams
            .GroupBy(e => FindRootSubjectName(e.FolderId, folderMap))
            .Select(g => new { SubjectName = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        int maxCount = grouped.Count > 0 ? grouped[0].Count : 1;

        return grouped
            .Select(x => new SubjectDistributionDto
            {
                SubjectName = x.SubjectName,
                ExamCount = x.Count,
                Percentage = (int)Math.Round(x.Count * 100.0 / maxCount)
            })
            .ToList();
    }

    private static string FindRootSubjectName(long folderId, Dictionary<long, Folder> folderMap)
    {
        long? currentId = folderId;
        Folder? root = null;

        while (currentId.HasValue && folderMap.TryGetValue(currentId.Value, out Folder? folder))
        {
            root = folder;
            currentId = folder.ParentId;
        }

        return root?.Subject?.Name ?? root?.Name ?? "Khác";
    }
}
