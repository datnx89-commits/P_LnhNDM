using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.Implement.Services;

namespace ExamFlow.Tests;

public class StudentExamServiceTests
{
    private static Exam CreateSamplePublicExam(long examId = 10, long ownerId = 2)
    {
        return new Exam
        {
            Id = examId,
            OwnerId = ownerId,
            FolderId = 5,
            Title = "Midterm Calculus 1",
            MaterialType = "PRACTICE_TEST",
            DefaultPaperSize = "A4",
            Visibility = "PUBLIC",
            AnswerVisibility = "NONE",
            HasAnswerKey = true,
            QuestionCount = 1,
            UpdatedAt = DateTime.UtcNow,
            Owner = new User { Id = ownerId, FullName = "Dr. Nguyen" },
            Folder = new Folder
            {
                Id = 5,
                Name = "Chapter 1",
                SubjectId = 1,
                GradeLevelId = 3,
                Subject = new Subject { Id = 1, Name = "Mathematics" },
                GradeLevel = new GradeLevel { Id = 3, Name = "Grade 12", SortOrder = 3 }
            },
            ExamQuestions = new List<ExamQuestion>
            {
                new()
                {
                    Id = 100,
                    ExamId = examId,
                    QuestionOrder = 1,
                    QuestionType = "SINGLE_CHOICE",
                    Content = "What is 2 + 2?",
                    Explanation = "Secret explanation",
                    QuestionOptions = new List<QuestionOption>
                    {
                        new() { Id = 1001, QuestionId = 100, OptionOrder = 1, OptionLabel = "A", Content = "3", IsCorrect = false },
                        new() { Id = 1002, QuestionId = 100, OptionOrder = 2, OptionLabel = "B", Content = "4", IsCorrect = true }
                    }
                }
            }
        };
    }

    [Fact]
    public async Task SearchPublicExamsAsync_MarksBookmarkedExamsAndNormalizesPagination()
    {
        var repo = new FakeStudentExamRepository
        {
            Exams = new List<Exam> { CreateSamplePublicExam(10), CreateSamplePublicExam(11) },
            BookmarkedExamIds = new HashSet<long> { 10 }
        };
        var service = new StudentExamService(repo);

        var result = await service.SearchPublicExamsAsync(1, new PublicExamFilterRequest { Page = -5, PageSize = 500 });

        Assert.Equal(1, result.Page);
        Assert.Equal(100, result.PageSize);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(1, result.TotalPages);
        Assert.True(result.Items.Single(i => i.ExamId == 10).IsBookmarked);
        Assert.False(result.Items.Single(i => i.ExamId == 11).IsBookmarked);
    }

    [Fact]
    public async Task GetPublicExamDetailAsync_ReturnsNullWhenExamMissing()
    {
        var repo = new FakeStudentExamRepository();
        var service = new StudentExamService(repo);

        var detail = await service.GetPublicExamDetailAsync(1, 999);

        Assert.Null(detail);
    }

    [Fact]
    public async Task GetPublicExamDetailAsync_DoesNotExposeAnswerKeyOrExplanationProperties()
    {
        var repo = new FakeStudentExamRepository
        {
            Exams = new List<Exam> { CreateSamplePublicExam(10) }
        };
        var service = new StudentExamService(repo);

        var detail = await service.GetPublicExamDetailAsync(1, 10);

        Assert.NotNull(detail);
        Assert.Single(detail!.Questions);
        Assert.Equal(2, detail.Questions[0].Options.Count);
        Assert.Equal("B", detail.Questions[0].Options[1].OptionLabel);

        // BR-12: Verify DTO contract itself cannot leak IsCorrect or Explanation.
        Assert.Null(typeof(PublicExamQuestionDto).GetProperty("Explanation"));
        Assert.Null(typeof(PublicQuestionOptionDto).GetProperty("IsCorrect"));
    }

    [Fact]
    public async Task AddBookmarkAsync_ReturnsFalseForNonPublicExam()
    {
        var repo = new FakeStudentExamRepository { IsPublic = false };
        var service = new StudentExamService(repo);

        var added = await service.AddBookmarkAsync(1, 10);

        Assert.False(added);
        Assert.Empty(repo.AddedBookmarks);
    }

    [Fact]
    public async Task AddAndRemoveBookmarkAsync_UpdatesBookmarksAndCount()
    {
        var repo = new FakeStudentExamRepository
        {
            Exams = new List<Exam> { CreateSamplePublicExam(10) },
            IsPublic = true
        };
        var service = new StudentExamService(repo);

        var added = await service.AddBookmarkAsync(7, 10);
        var countAfterAdd = await service.GetBookmarkedExamCountAsync(7);
        var listAfterAdd = await service.GetBookmarkedExamsAsync(7);
        var removed = await service.RemoveBookmarkAsync(7, 10);
        var countAfterRemove = await service.GetBookmarkedExamCountAsync(7);

        Assert.True(added);
        Assert.Equal(1, countAfterAdd);
        Assert.Single(listAfterAdd);
        Assert.True(listAfterAdd[0].IsBookmarked);
        Assert.True(removed);
        Assert.Equal(0, countAfterRemove);
    }

    [Fact]
    public async Task SubmitErrorReportAsync_RejectsEmptyDescription()
    {
        var repo = new FakeStudentExamRepository { Exams = new List<Exam> { CreateSamplePublicExam(10) } };
        var service = new StudentExamService(repo);

        var result = await service.SubmitErrorReportAsync(1, new CreateErrorReportRequest
        {
            ExamId = 10,
            Category = "WRONG_ANSWER",
            Description = "   "
        });

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task SubmitErrorReportAsync_RejectsInvalidCategory()
    {
        var repo = new FakeStudentExamRepository { Exams = new List<Exam> { CreateSamplePublicExam(10) } };
        var service = new StudentExamService(repo);

        var result = await service.SubmitErrorReportAsync(1, new CreateErrorReportRequest
        {
            ExamId = 10,
            Category = "RANDOM_CATEGORY",
            Description = "Something looks wrong."
        });

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
        Assert.Contains("Invalid report category", result.ErrorMessage);
    }

    [Fact]
    public async Task SubmitErrorReportAsync_RejectsQuestionNotBelongingToExam()
    {
        var repo = new FakeStudentExamRepository
        {
            Exams = new List<Exam> { CreateSamplePublicExam(10) },
            QuestionBelongsToExam = false
        };
        var service = new StudentExamService(repo);

        var result = await service.SubmitErrorReportAsync(1, new CreateErrorReportRequest
        {
            ExamId = 10,
            QuestionId = 999,
            Category = "DISPLAY_ERROR",
            Description = "Broken text"
        });

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task SubmitErrorReportAsync_Returns409ConflictOnDuplicatePendingReport()
    {
        var repo = new FakeStudentExamRepository
        {
            Exams = new List<Exam> { CreateSamplePublicExam(10) },
            QuestionBelongsToExam = true,
            HasPendingReport = true
        };
        var service = new StudentExamService(repo);

        var result = await service.SubmitErrorReportAsync(1, new CreateErrorReportRequest
        {
            ExamId = 10,
            QuestionId = 100,
            Category = "WRONG_ANSWER",
            Description = "Option B should be correct."
        });

        Assert.False(result.Success);
        Assert.Equal(409, result.StatusCode);
        Assert.Null(result.Report);
        Assert.Contains("pending", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SubmitErrorReportAsync_CreatesReportWithStandardNotificationType()
    {
        var repo = new FakeStudentExamRepository
        {
            Exams = new List<Exam> { CreateSamplePublicExam(10, ownerId: 42) },
            QuestionBelongsToExam = true,
            HasPendingReport = false
        };
        var service = new StudentExamService(repo);

        var result = await service.SubmitErrorReportAsync(7, new CreateErrorReportRequest
        {
            ExamId = 10,
            QuestionId = 100,
            Category = "wrong_answer",
            Description = "Typo in option A"
        });

        Assert.True(result.Success);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(result.Report);
        Assert.Equal("PENDING", result.Report!.Status);
        Assert.Equal("WRONG_ANSWER", result.Report.Category);
        Assert.Equal("EXAM_CONTENT", result.Report.ReportScope);
        Assert.Single(repo.AddedReports);
        Assert.Single(repo.AddedNotifications);
        Assert.Equal(42, repo.AddedNotifications[0].UserId);
        Assert.Equal("EXAM_ERROR_REPORTED", repo.AddedNotifications[0].Type);
    }

    [Fact]
    public async Task SubmitErrorReportAsync_SetsViolationScopeForPolicyViolation()
    {
        var repo = new FakeStudentExamRepository
        {
            Exams = new List<Exam> { CreateSamplePublicExam(10, ownerId: 42) },
            HasPendingReport = false
        };
        var service = new StudentExamService(repo);

        var result = await service.SubmitErrorReportAsync(7, new CreateErrorReportRequest
        {
            ExamId = 10,
            Category = "POLICY_VIOLATION",
            Description = "Inappropriate content."
        });

        Assert.True(result.Success);
        Assert.Equal("VIOLATION_OR_SYSTEM", result.Report!.ReportScope);
        Assert.Equal("POLICY_VIOLATION", result.Report.Category);
    }

    [Fact]
    public async Task SearchPublicExamsAsync_ResolvesSubjectAndGradeFromAncestorFolders()
    {
        var subjectFolder = new Folder
        {
            Id = 1,
            Name = "Toán học",
            Level = 1,
            SubjectId = 1,
            Subject = new Subject { Id = 1, Name = "Toán học" }
        };
        var gradeFolder = new Folder
        {
            Id = 2,
            Name = "Khối 10",
            Level = 2,
            ParentId = 1,
            Parent = subjectFolder,
            GradeLevelId = 2,
            GradeLevel = new GradeLevel { Id = 2, Name = "Khối 10", SortOrder = 2 }
        };
        var leafFolder = new Folder
        {
            Id = 3,
            Name = "Học kỳ 1 - Đại số",
            Level = 3,
            ParentId = 2,
            Parent = gradeFolder
        };

        var exam = CreateSamplePublicExam(20);
        exam.FolderId = 3;
        exam.Folder = leafFolder;

        var repo = new FakeStudentExamRepository { Exams = new List<Exam> { exam } };
        var service = new StudentExamService(repo);

        var result = await service.SearchPublicExamsAsync(1, new PublicExamFilterRequest());

        var item = Assert.Single(result.Items);
        Assert.Equal(1, item.SubjectId);
        Assert.Equal("Toán học", item.SubjectName);
        Assert.Equal(2, item.GradeLevelId);
        Assert.Equal("Khối 10", item.GradeLevelName);
        Assert.Equal("Học kỳ 1 - Đại số", item.FolderName);
    }

    private sealed class FakeStudentExamRepository : IStudentExamRepository
    {
        public List<Exam> Exams { get; set; } = new();
        public HashSet<long> BookmarkedExamIds { get; set; } = new();
        public bool IsPublic { get; set; } = true;
        public bool HasPendingReport { get; set; }
        public bool QuestionBelongsToExam { get; set; } = true;
        public List<ExamBookmark> AddedBookmarks { get; } = new();
        public List<ExamErrorReport> AddedReports { get; } = new();
        public List<Notification> AddedNotifications { get; } = new();

        public Task<List<GradeLevel>> GetActiveGradeLevelsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<GradeLevel>());

        public Task<List<Folder>> GetPublicFoldersAsync(long? subjectId, long? gradeLevelId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<Folder>());

        public Task<(List<Exam> Items, int TotalCount)> SearchPublicExamsAsync(PublicExamFilterRequest filter, CancellationToken cancellationToken = default) =>
            Task.FromResult((Exams, Exams.Count));

        public Task<Exam?> GetPublicExamDetailAsync(long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Exams.FirstOrDefault(e => e.Id == examId));

        public Task<HashSet<long>> GetBookmarkedExamIdsAsync(long studentId, IEnumerable<long> examIds, CancellationToken cancellationToken = default) =>
            Task.FromResult(BookmarkedExamIds);

        public Task<List<Exam>> GetBookmarkedExamsAsync(long studentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Exams.Where(e => BookmarkedExamIds.Contains(e.Id)).ToList());

        public Task<int> GetBookmarkedExamCountAsync(long studentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(BookmarkedExamIds.Count);

        public Task<bool> IsExamPublicAsync(long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(IsPublic);

        public Task<bool> BookmarkExistsAsync(long studentId, long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(BookmarkedExamIds.Contains(examId));

        public Task AddBookmarkAsync(ExamBookmark bookmark, CancellationToken cancellationToken = default)
        {
            AddedBookmarks.Add(bookmark);
            BookmarkedExamIds.Add(bookmark.ExamId);
            return Task.CompletedTask;
        }

        public Task<bool> RemoveBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(BookmarkedExamIds.Remove(examId));

        public Task<bool> HasPendingErrorReportAsync(long reporterId, long examId, long? questionId, CancellationToken cancellationToken = default) =>
            Task.FromResult(HasPendingReport);

        public Task<bool> QuestionBelongsToExamAsync(long examId, long questionId, CancellationToken cancellationToken = default) =>
            Task.FromResult(QuestionBelongsToExam);

        public Task AddErrorReportAsync(ExamErrorReport report, Notification? lecturerNotification, CancellationToken cancellationToken = default)
        {
            AddedReports.Add(report);
            if (lecturerNotification is not null)
            {
                AddedNotifications.Add(lecturerNotification);
            }
            return Task.CompletedTask;
        }
    }
}
