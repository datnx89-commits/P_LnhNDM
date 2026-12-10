using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.Implement.Services;

namespace ExamFlow.Tests;

public class StudentLibraryServiceTests
{
    private static Exam CreatePublicExam(long id, string visibility = "PUBLIC", bool hidden = false)
    {
        return new Exam
        {
            Id = id,
            OwnerId = 2,
            FolderId = 5,
            Title = $"Exam {id}",
            MaterialType = "TEST",
            DefaultPaperSize = "A4",
            Visibility = visibility,
            AnswerVisibility = "NONE",
            HasAnswerKey = true,
            QuestionCount = 1,
            IsModeratedHidden = hidden,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Owner = new User { Id = 2, FullName = "Dr. Tuan" },
            Folder = new Folder
            {
                Id = 5,
                Name = "Chapter 1",
                SubjectId = 1,
                GradeLevelId = 3,
                Subject = new Subject { Id = 1, Name = "Calculus" },
                GradeLevel = new GradeLevel { Id = 3, Name = "Year 1", SortOrder = 1 }
            },
            ExamQuestions = new List<ExamQuestion>
            {
                new()
                {
                    Id = 100,
                    ExamId = id,
                    QuestionOrder = 1,
                    QuestionType = "MCQ",
                    Content = "2 + 2 = ?",
                    Explanation = "Hidden explanation",
                    QuestionOptions = new List<QuestionOption>
                    {
                        new() { Id = 1, QuestionId = 100, OptionOrder = 1, OptionLabel = "A", Content = "3", IsCorrect = false },
                        new() { Id = 2, QuestionId = 100, OptionOrder = 2, OptionLabel = "B", Content = "4", IsCorrect = true }
                    }
                }
            }
        };
    }

    [Fact]
    public async Task SearchPublicExamsAsync_ReturnsStandardPaginationAndBookmarkFlags()
    {
        var libRepo = new StubLibraryRepo { Exams = new List<Exam> { CreatePublicExam(10), CreatePublicExam(11) } };
        var bmRepo = new StubBookmarkRepo { BookmarkedIds = new HashSet<long> { 10 } };
        var service = new StudentLibraryService(libRepo, bmRepo);

        var result = await service.SearchPublicExamsAsync(3, new StudentLibraryExamFilterRequestDto { Page = 1, PageSize = 10 });

        Assert.Equal(2, result.Pagination.TotalItems);
        Assert.Equal(1, result.Pagination.TotalPages);
        Assert.True(result.Items.Single(x => x.Id == 10).IsBookmarked);
        Assert.False(result.Items.Single(x => x.Id == 11).IsBookmarked);
    }

    [Fact]
    public async Task GetPublicCollectionDetailAsync_HidesPrivateAndModeratedChildExams_BR15()
    {
        var collection = new ExamCollection
        {
            Id = 1,
            OwnerId = 2,
            Title = "Midterm Pack",
            Visibility = "PUBLIC",
            UpdatedAt = DateTime.UtcNow,
            Owner = new User { Id = 2, FullName = "Dr. Tuan" },
            ExamCollectionItems = new List<ExamCollectionItem>
            {
                new() { Id = 1, ItemOrder = 1, ExamId = 10, Exam = CreatePublicExam(10, "PUBLIC", hidden: false) },
                new() { Id = 2, ItemOrder = 2, ExamId = 11, Exam = CreatePublicExam(11, "PRIVATE", hidden: false) },
                new() { Id = 3, ItemOrder = 3, ExamId = 12, Exam = CreatePublicExam(12, "PUBLIC", hidden: true) }
            }
        };
        var service = new StudentLibraryService(new StubLibraryRepo { Collection = collection }, new StubBookmarkRepo());

        var detail = await service.GetPublicCollectionDetailAsync(3, 1);

        Assert.NotNull(detail);
        Assert.Equal(1, detail!.ExamCount);
        Assert.Single(detail.Exams);
        Assert.Equal(10, detail.Exams[0].Id);
    }

    [Fact]
    public async Task PutBookmarkAsync_IsIdempotentForPublicExam()
    {
        var libRepo = new StubLibraryRepo { IsPublic = true };
        var bmRepo = new StubBookmarkRepo();
        var service = new StudentBookmarkService(bmRepo, libRepo);

        var first = await service.PutBookmarkAsync(3, 10);
        var second = await service.PutBookmarkAsync(3, 10);

        Assert.True(first);
        Assert.True(second);
        Assert.Single(bmRepo.Added);
    }

    private sealed class StubLibraryRepo : IStudentLibraryRepository
    {
        public List<Exam> Exams { get; set; } = new();
        public ExamCollection? Collection { get; set; }
        public bool IsPublic { get; set; } = true;

        public Task<(List<Exam> Items, int TotalCount)> SearchPublicExamsAsync(StudentLibraryExamFilterRequestDto filter, CancellationToken cancellationToken = default) =>
            Task.FromResult((Exams, Exams.Count));

        public Task<Exam?> GetPublicExamDetailAsync(long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Exams.FirstOrDefault(e => e.Id == examId));

        public Task<int> CountStudentAttemptsAsync(long studentId, long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(0);

        public Task<(List<ExamCollection> Items, int TotalCount)> SearchPublicCollectionsAsync(StudentCollectionFilterRequestDto filter, CancellationToken cancellationToken = default) =>
            Task.FromResult((Collection is null ? new List<ExamCollection>() : new List<ExamCollection> { Collection }, Collection is null ? 0 : 1));

        public Task<ExamCollection?> GetPublicCollectionDetailAsync(long collectionId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Collection);

        public Task<bool> IsExamPublicAsync(long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(IsPublic);
    }

    private sealed class StubBookmarkRepo : IStudentBookmarkRepository
    {
        public HashSet<long> BookmarkedIds { get; set; } = new();
        public List<ExamBookmark> Added { get; } = new();

        public Task<HashSet<long>> GetBookmarkedExamIdsAsync(long studentId, IEnumerable<long> examIds, CancellationToken cancellationToken = default) =>
            Task.FromResult(BookmarkedIds);

        public Task<(List<Exam> Items, int TotalCount)> GetBookmarkedExamsAsync(long studentId, long? subjectId, int page, int pageSize, CancellationToken cancellationToken = default) =>
            Task.FromResult((new List<Exam>(), 0));

        public Task<bool> ExistsAsync(long studentId, long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(BookmarkedIds.Contains(examId));

        public Task AddAsync(ExamBookmark bookmark, CancellationToken cancellationToken = default)
        {
            Added.Add(bookmark);
            BookmarkedIds.Add(bookmark.ExamId);
            return Task.CompletedTask;
        }

        public Task<bool> RemoveAsync(long studentId, long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(BookmarkedIds.Remove(examId));
    }
}
