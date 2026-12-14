using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.Implement.Services;

namespace ExamFlow.Tests;

public class LecturerDashboardServiceTests
{
    [Fact]
    public async Task GetDashboard_Computes_Stats_FolderPath_And_SubjectDistribution()
    {
        var math = new Subject { Id = 1, Name = "Toán học" };
        var rootFolder = new Folder { Id = 1, OwnerId = 7, Level = 1, Name = "Toán học", SubjectId = 1, Subject = math };
        var childFolder = new Folder { Id = 2, OwnerId = 7, ParentId = 1, Level = 2, Name = "Lớp 10A" };

        var exam1 = new Exam
        {
            Id = 10,
            OwnerId = 7,
            FolderId = 2,
            Title = "Kiểm tra 15 phút",
            Visibility = "PUBLIC",
            AnswerVisibility = "WITH_ANSWERS",
            QuestionCount = 20,
            UpdatedAt = DateTime.UtcNow
        };
        var exam2 = new Exam
        {
            Id = 11,
            OwnerId = 7,
            FolderId = 2,
            Title = "Đề nháp",
            Visibility = "PRIVATE",
            AnswerVisibility = "NONE",
            QuestionCount = 10,
            UpdatedAt = DateTime.UtcNow.AddHours(-2)
        };
        var report = new ExamErrorReport
        {
            Id = 100,
            ExamId = 10,
            Exam = exam1,
            ReportScope = "EXAM_CONTENT",
            Status = "PENDING",
            Description = "Câu 3 sai đáp án",
            CreatedAt = DateTime.UtcNow
        };

        var repo = new FakeDashboardRepo(new() { rootFolder, childFolder }, new() { exam1, exam2 }, new() { report });
        var service = new LecturerDashboardService(repo);

        LecturerDashboardResponseDto result = await service.GetDashboardAsync(7);

        Assert.Equal(2, result.TotalFolders);
        Assert.Equal(2, result.TotalExams);
        Assert.Equal(1, result.PublicExams);
        Assert.Equal(1, result.PendingReportsCount);
        Assert.Equal("Toán học / Lớp 10A", result.RecentExams[0].FolderPath);
        Assert.Single(result.SubjectDistribution);
        Assert.Equal("Toán học", result.SubjectDistribution[0].SubjectName);
        Assert.Equal(100, result.SubjectDistribution[0].Percentage);
    }

    private class FakeDashboardRepo : ILecturerDashboardRepository
    {
        private readonly List<Folder> _folders;
        private readonly List<Exam> _exams;
        private readonly List<ExamErrorReport> _reports;

        public FakeDashboardRepo(List<Folder> folders, List<Exam> exams, List<ExamErrorReport> reports)
        {
            _folders = folders;
            _exams = exams;
            _reports = reports;
        }

        public Task<List<Folder>> GetActiveFoldersAsync(long ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_folders);

        public Task<List<Exam>> GetActiveExamsAsync(long ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_exams);

        public Task<List<ExamErrorReport>> GetPendingExamReportsAsync(long ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_reports);
    }
}
