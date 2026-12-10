using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.Implement.Services;

namespace ExamFlow.Tests;

public class StudentErrorReportServiceTests
{
    [Fact]
    public async Task SubmitReportAsync_Returns409OnDuplicatePendingReport_BR16()
    {
        var reportRepo = new StubReportRepo { HasPending = true, QuestionBelongs = true };
        var libRepo = new StubLibraryRepo
        {
            Exam = new Exam { Id = 10, OwnerId = 42, Title = "Midterm" }
        };
        var service = new StudentErrorReportService(reportRepo, libRepo);

        var result = await service.SubmitReportAsync(3, new CreateStudentErrorReportRequestDto
        {
            ExamId = 10,
            QuestionId = 100,
            Category = "WRONG_ANSWER",
            Description = "Option B should be correct."
        });

        Assert.False(result.Success);
        Assert.Equal(409, result.StatusCode);
        Assert.Equal("BR16_DUPLICATE_PENDING_REPORT", result.ErrorCode);
    }

    [Fact]
    public async Task SubmitReportAsync_Creates201ReportAndLecturerNotification()
    {
        var reportRepo = new StubReportRepo { HasPending = false, QuestionBelongs = true };
        var libRepo = new StubLibraryRepo
        {
            Exam = new Exam { Id = 10, OwnerId = 42, Title = "Midterm" }
        };
        var service = new StudentErrorReportService(reportRepo, libRepo);

        var result = await service.SubmitReportAsync(3, new CreateStudentErrorReportRequestDto
        {
            ExamId = 10,
            QuestionId = 100,
            Category = "wrong_answer",
            Description = "Typo in option A."
        });

        Assert.True(result.Success);
        Assert.Equal(201, result.StatusCode);
        Assert.NotNull(result.Report);
        Assert.Equal("PENDING", result.Report!.Status);
        Assert.Single(reportRepo.SavedReports);
        Assert.Single(reportRepo.SavedNotifications);
        Assert.Equal(42, reportRepo.SavedNotifications[0].UserId);
    }

    private sealed class StubReportRepo : IStudentErrorReportRepository
    {
        public bool HasPending { get; set; }
        public bool QuestionBelongs { get; set; } = true;
        public List<ExamErrorReport> SavedReports { get; } = new();
        public List<Notification> SavedNotifications { get; } = new();

        public Task<(List<ExamErrorReport> Items, int TotalCount)> GetByReporterAsync(long reporterId, string? status, int page, int pageSize, CancellationToken cancellationToken = default) =>
            Task.FromResult((SavedReports, SavedReports.Count));

        public Task<bool> HasPendingReportAsync(long reporterId, long? examId, long? questionId, CancellationToken cancellationToken = default) =>
            Task.FromResult(HasPending);

        public Task<bool> QuestionBelongsToExamAsync(long examId, long questionId, CancellationToken cancellationToken = default) =>
            Task.FromResult(QuestionBelongs);

        public Task AddReportAsync(ExamErrorReport report, Notification? notification, CancellationToken cancellationToken = default)
        {
            SavedReports.Add(report);
            if (notification is not null) SavedNotifications.Add(notification);
            return Task.CompletedTask;
        }
    }

    private sealed class StubLibraryRepo : IStudentLibraryRepository
    {
        public Exam? Exam { get; set; }

        public Task<(List<Exam> Items, int TotalCount)> SearchPublicExamsAsync(StudentLibraryExamFilterRequestDto filter, CancellationToken cancellationToken = default) =>
            Task.FromResult((new List<Exam>(), 0));

        public Task<Exam?> GetPublicExamDetailAsync(long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Exam);

        public Task<int> CountStudentAttemptsAsync(long studentId, long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(0);

        public Task<(List<ExamCollection> Items, int TotalCount)> SearchPublicCollectionsAsync(StudentCollectionFilterRequestDto filter, CancellationToken cancellationToken = default) =>
            Task.FromResult((new List<ExamCollection>(), 0));

        public Task<ExamCollection?> GetPublicCollectionDetailAsync(long collectionId, CancellationToken cancellationToken = default) =>
            Task.FromResult<ExamCollection?>(null);

        public Task<bool> IsExamPublicAsync(long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Exam is not null);
    }
}
