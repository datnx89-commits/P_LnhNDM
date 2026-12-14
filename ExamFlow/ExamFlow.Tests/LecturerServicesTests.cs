using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.DTOs.Notifications;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.Implement.Services;

namespace ExamFlow.Tests;

public class LecturerServicesTests
{
    [Fact]
    public async Task FolderCreate_Level1_WithoutSubject_Throws_400_BR06()
    {
        var service = new FolderService(new FakeFolderRepo(), new FakeCatalogRepo());

        AppException ex = await Assert.ThrowsAsync<AppException>(() =>
            service.CreateAsync(1, new CreateFolderRequestDto { Name = "Toán" }));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task FolderCreate_Level1_AllowsCustomName_WithStandardSubject()
    {
        var repo = new FakeFolderRepo();
        var catalog = new FakeCatalogRepo(subject: new Subject { Id = 10, Name = "Toán học" });
        var service = new FolderService(repo, catalog);

        FolderNodeDto created = await service.CreateAsync(1, new CreateFolderRequestDto
        {
            SubjectId = 10,
            Name = "Toán 10 - HK1 2026"
        });

        Assert.Equal("Toán 10 - HK1 2026", created.Name);
        Assert.Equal(10, created.SubjectId);
        Assert.Equal("Toán học", created.SubjectName);
        Assert.Null(repo.LastAdded?.GradeLevelId);
    }

    [Fact]
    public async Task FolderCreate_Level2And3_RespectsHierarchyConstraint()
    {
        var root = new Folder { Id = 1, OwnerId = 1, Level = 1, SubjectId = 10, Subject = new Subject { Id = 10, Name = "Toán học" }, Name = "Toán HK1" };
        var repo = new FakeFolderRepo(root);
        var catalog = new FakeCatalogRepo(gradeLevel: new GradeLevel { Id = 20, Name = "Lớp 10" });
        var service = new FolderService(repo, catalog);

        FolderNodeDto level2 = await service.CreateAsync(1, new CreateFolderRequestDto
        {
            ParentId = 1,
            GradeLevelId = 20,
            Name = "10A1"
        });

        Assert.Equal((byte)2, level2.Level);
        Assert.Equal("10A1", level2.Name);
        Assert.Null(repo.LastAdded?.SubjectId);
        Assert.Equal(20, repo.LastAdded?.GradeLevelId);
        Assert.Equal("Toán học", level2.SubjectName);

        var level2Entity = new Folder { Id = 2, OwnerId = 1, ParentId = 1, Level = 2, GradeLevelId = 20, GradeLevel = new GradeLevel { Id = 20, Name = "Lớp 10" }, Name = "10A1" };
        var repo3 = new FakeFolderRepo(level2Entity);
        var service3 = new FolderService(repo3, catalog);

        FolderNodeDto level3 = await service3.CreateAsync(1, new CreateFolderRequestDto
        {
            ParentId = 2,
            Name = "Chương 1"
        });

        Assert.Equal((byte)3, level3.Level);
        Assert.Null(repo3.LastAdded?.SubjectId);
        Assert.Null(repo3.LastAdded?.GradeLevelId);
    }

    [Fact]
    public async Task CollectionCreate_WithPrivateExam_Throws_400_BR15()
    {
        var service = new ExamCollectionService(new FakeCollectionRepo(publicIds: new() { 10 }));

        AppException ex = await Assert.ThrowsAsync<AppException>(() =>
            service.CreateAsync(1, new SaveCollectionRequestDto
            {
                Title = "Bộ đề giữa kỳ",
                Visibility = "PUBLIC",
                ExamIds = new() { 10, 99 } // 99 không phải đề PUBLIC
            }));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task HandleErrorReport_Resolves_And_Notifies_Student_BR16()
    {
        var report = new ExamErrorReport
        {
            Id = 5,
            ReporterId = 42,
            ExamId = 10,
            Exam = new Exam { Id = 10, OwnerId = 1, Title = "Đề Toán 10" },
            ReportScope = "EXAM_CONTENT",
            Category = "WRONG_ANSWER",
            Description = "Câu 2 sai đáp án",
            Status = "PENDING"
        };

        var fakeNotif = new FakeNotificationService();
        var service = new LecturerErrorReportService(new FakeReportRepo(report), fakeNotif);

        LecturerErrorReportDto result = await service.HandleReportAsync(1, 5, new HandleErrorReportRequestDto
        {
            Status = "RESOLVED",
            HandlerNote = "Đã sửa lại đáp án B."
        });

        Assert.Equal("RESOLVED", result.Status);
        Assert.Equal(42, fakeNotif.LastUserId);
        Assert.Equal("ERROR_REPORT_RESOLVED", fakeNotif.LastType);
    }

    private class FakeFolderRepo : IFolderRepository
    {
        private readonly Folder? _existing;
        public Folder? LastAdded { get; private set; }
        public FakeFolderRepo(Folder? existing = null) => _existing = existing;

        public Task<List<Folder>> GetActiveByOwnerAsync(long ownerId, CancellationToken ct = default) => Task.FromResult(new List<Folder>());
        public Task<Folder?> GetByIdForOwnerAsync(long id, long ownerId, bool includeDeleted = false, CancellationToken ct = default) =>
            Task.FromResult(_existing?.Id == id ? _existing : null);
        public Task<Dictionary<long, int>> GetActiveExamCountsByOwnerAsync(long ownerId, CancellationToken ct = default) => Task.FromResult(new Dictionary<long, int>());
        public Task<List<Exam>> GetActiveExamsInFoldersAsync(long ownerId, List<long> folderIds, CancellationToken ct = default) => Task.FromResult(new List<Exam>());
        public Task AddAsync(Folder folder, CancellationToken ct = default) { LastAdded = folder; return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private class FakeCatalogRepo : ICatalogRepository
    {
        private readonly Subject? _subject;
        private readonly GradeLevel? _gradeLevel;
        public FakeCatalogRepo(Subject? subject = null, GradeLevel? gradeLevel = null)
        {
            _subject = subject;
            _gradeLevel = gradeLevel;
        }

        public Task<List<Subject>> GetVisibleSubjectsAsync(CancellationToken ct = default) => Task.FromResult(new List<Subject>());
        public Task<List<GradeLevel>> GetVisibleGradeLevelsAsync(CancellationToken ct = default) => Task.FromResult(new List<GradeLevel>());
        public Task<Subject?> GetVisibleSubjectByIdAsync(long id, CancellationToken ct = default) => Task.FromResult(_subject?.Id == id ? _subject : null);
        public Task<GradeLevel?> GetVisibleGradeLevelByIdAsync(long id, CancellationToken ct = default) => Task.FromResult(_gradeLevel?.Id == id ? _gradeLevel : null);
    }

    private class FakeCollectionRepo : IExamCollectionRepository
    {
        private readonly HashSet<long> _publicIds;
        public FakeCollectionRepo(HashSet<long> publicIds) => _publicIds = publicIds;

        public Task<List<ExamCollection>> GetActiveByOwnerAsync(long ownerId, CancellationToken ct = default) => Task.FromResult(new List<ExamCollection>());
        public Task<ExamCollection?> GetByIdForOwnerAsync(long id, long ownerId, bool includeItems = false, CancellationToken ct = default) => Task.FromResult<ExamCollection?>(null);
        public Task<List<Exam>> GetPublicExamsByIdsForOwnerAsync(long ownerId, List<long> examIds, CancellationToken ct = default) =>
            Task.FromResult(examIds.Where(id => _publicIds.Contains(id)).Select(id => new Exam { Id = id, Visibility = "PUBLIC" }).ToList());
        public Task AddAsync(ExamCollection collection, CancellationToken ct = default) => Task.CompletedTask;
        public void RemoveItems(IEnumerable<ExamCollectionItem> items) { }
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private class FakeReportRepo : ILecturerErrorReportRepository
    {
        private readonly ExamErrorReport _report;
        public FakeReportRepo(ExamErrorReport report) => _report = report;

        public Task<List<ExamErrorReport>> GetByLecturerAsync(long lecturerId, string? status, long? examId, CancellationToken ct = default) =>
            Task.FromResult(new List<ExamErrorReport> { _report });
        public Task<ExamErrorReport?> GetByIdForLecturerAsync(long reportId, long lecturerId, CancellationToken ct = default) =>
            Task.FromResult<ExamErrorReport?>(_report.Id == reportId ? _report : null);
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private class FakeNotificationService : INotificationService
    {
        public long? LastUserId { get; private set; }
        public string? LastType { get; private set; }

        public Task<PagedResultDto<NotificationItemDto>> GetMyNotificationsAsync(long userId, bool? isRead, int page, int pageSize, CancellationToken ct = default) =>
            Task.FromResult(new PagedResultDto<NotificationItemDto>());
        public Task MarkAsReadAsync(long userId, long notificationId, CancellationToken ct = default) => Task.CompletedTask;
        public Task MarkAllAsReadAsync(long userId, CancellationToken ct = default) => Task.CompletedTask;
        public Task CreateAsync(long userId, string type, string title, string message, string? referenceType = null, long? referenceId = null, CancellationToken ct = default)
        {
            LastUserId = userId;
            LastType = type;
            return Task.CompletedTask;
        }
    }
}
