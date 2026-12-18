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
    public async Task FolderUpdate_UpdatesSortOrder_GradeLevel_And_EnforcesParentHierarchy()
    {
        var root1 = new Folder { Id = 1, OwnerId = 1, Level = 1, SubjectId = 10, Name = "Toán" };
        var root2 = new Folder { Id = 2, OwnerId = 1, Level = 1, SubjectId = 11, Name = "Lý" };
        var child = new Folder { Id = 3, OwnerId = 1, ParentId = 1, Level = 2, GradeLevelId = 20, Name = "10A1" };
        var repo = new FakeFolderRepo(root1, root2, child);
        var catalog = new FakeCatalogRepo(gradeLevel: new GradeLevel { Id = 21, Name = "Lớp 11" });
        var service = new FolderService(repo, catalog);

        FolderNodeDto updated = await service.UpdateAsync(1, 3, new UpdateFolderRequestDto
        {
            Name = "11A1",
            SortOrder = 5,
            GradeLevelId = 21,
            ParentId = 2
        });

        Assert.Equal("11A1", updated.Name);
        Assert.Equal(5, updated.SortOrder);
        Assert.Equal(21, updated.GradeLevelId);
        Assert.Equal(2, updated.ParentId);

        AppException ex = await Assert.ThrowsAsync<AppException>(() =>
            service.UpdateAsync(1, 1, new UpdateFolderRequestDto { ParentId = 2 }));
        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task FolderCreate_DuplicateNameInSameParent_Throws_409()
    {
        var existing = new Folder { Id = 1, OwnerId = 1, ParentId = null, Level = 1, SubjectId = 10, Name = "Hóa học 10" };
        var repo = new FakeFolderRepo(existing);
        var catalog = new FakeCatalogRepo(subject: new Subject { Id = 10, Name = "Hóa học" });
        var service = new FolderService(repo, catalog);

        AppException ex = await Assert.ThrowsAsync<AppException>(() =>
            service.CreateAsync(1, new CreateFolderRequestDto { SubjectId = 10, Name = "  hóa học 10  " }));

        Assert.Equal(409, ex.StatusCode);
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
        Assert.Equal("EXAM_ERROR_RESOLVED", fakeNotif.LastType);
    }

    [Fact]
    public async Task TrashPermanentDelete_Folder_DeletesExamsAndChildrenBottomUp()
    {
        var now = DateTime.UtcNow;
        var root = new Folder { Id = 1, OwnerId = 1, Level = 1, Name = "Hóa học", DeletedAt = now };
        var child = new Folder { Id = 2, OwnerId = 1, ParentId = 1, Level = 2, Name = "Lớp 10", DeletedAt = now };
        var grandChild = new Folder { Id = 3, OwnerId = 1, ParentId = 2, Level = 3, Name = "Chương 1", DeletedAt = now };
        var exam = new Exam { Id = 99, OwnerId = 1, FolderId = 3, Title = "Đề 15p", DeletedAt = now };
        var repo = new FakeTrashRepo(new() { root, child, grandChild }, new() { exam });
        var service = new TrashService(repo);

        await service.PermanentDeleteAsync(1, "FOLDER", 1);

        Assert.Equal(new List<long> { 99 }, repo.HardDeletedExamIds);
        Assert.Equal(new List<long> { 3, 2, 1 }, repo.RemovedFolderIds);
    }

    [Fact]
    public async Task TrashGetAndRestore_GroupsDeletedSubtreeUnderRootFolder()
    {
        var now = DateTime.UtcNow;
        var root = new Folder { Id = 1, OwnerId = 1, Level = 1, Name = "Hóa học", DeletedAt = now };
        var child = new Folder { Id = 2, OwnerId = 1, ParentId = 1, Level = 2, Name = "Lớp 10", DeletedAt = now };
        var examInRoot = new Exam { Id = 99, OwnerId = 1, FolderId = 2, Title = "Đề 15p", DeletedAt = now };
        var standaloneExam = new Exam { Id = 100, OwnerId = 1, FolderId = 50, Title = "Đề lẻ", DeletedAt = now };
        var repo = new FakeTrashRepo(new() { root, child }, new() { examInRoot, standaloneExam });
        var service = new TrashService(repo);

        List<TrashItemDto> list = await service.GetTrashAsync(1, "ALL");

        Assert.Equal(2, list.Count);
        Assert.Contains(list, i => i.ItemType == "FOLDER" && i.Id == 1 && i.Name == "Hóa học (1 thư mục con, 1 đề)");
        Assert.Contains(list, i => i.ItemType == "EXAM" && i.Id == 100);

        await service.RestoreAsync(1, "FOLDER", 1);

        Assert.Null(root.DeletedAt);
        Assert.Null(child.DeletedAt);
        Assert.Null(examInRoot.DeletedAt);
        Assert.NotNull(standaloneExam.DeletedAt);
    }

    [Fact]
    public async Task BulkExamActions_Move_Visibility_And_SoftDelete_Work()
    {
        var folder1 = new Folder { Id = 1, OwnerId = 1, Level = 1, Name = "Toán" };
        var folder2 = new Folder { Id = 2, OwnerId = 1, Level = 1, Name = "Lý" };
        var exam1 = new Exam { Id = 10, OwnerId = 1, FolderId = 1, Title = "Đề 1", HasAnswerKey = true, Visibility = "PRIVATE", AnswerVisibility = "NONE" };
        var exam2 = new Exam { Id = 11, OwnerId = 1, FolderId = 1, Title = "Đề 2", HasAnswerKey = true, Visibility = "PRIVATE", AnswerVisibility = "NONE" };

        var examRepo = new FakeLecturerExamRepo(exam1, exam2);
        var folderRepo = new FakeFolderRepo(folder1, folder2);
        var service = new LecturerExamService(examRepo, folderRepo);

        BulkActionResultDto moved = await service.BulkMoveAsync(1, new BulkMoveExamsRequestDto { ExamIds = new() { 10, 11 }, TargetFolderId = 2 });
        Assert.Equal(2, moved.AffectedCount);
        Assert.Equal(2, exam1.FolderId);
        Assert.Equal(2, exam2.FolderId);

        BulkActionResultDto vis = await service.BulkUpdateVisibilityAsync(1, new BulkVisibilityExamsRequestDto
        {
            ExamIds = new() { 10, 11 },
            Visibility = "PUBLIC",
            AnswerVisibility = "WITH_ANSWERS"
        });
        Assert.Equal(2, vis.AffectedCount);
        Assert.Equal("PUBLIC", exam1.Visibility);
        Assert.Equal("WITH_ANSWERS", exam2.AnswerVisibility);

        BulkActionResultDto deleted = await service.BulkSoftDeleteAsync(1, new BulkDeleteExamsRequestDto { ExamIds = new() { 10 } });
        Assert.Equal(1, deleted.AffectedCount);
        Assert.NotNull(exam1.DeletedAt);
        Assert.Null(exam2.DeletedAt);

        AppException ex = await Assert.ThrowsAsync<AppException>(() =>
            service.BulkSoftDeleteAsync(1, new BulkDeleteExamsRequestDto { ExamIds = new() }));
        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task NotificationService_UnreadCount_DetailAutoRead_AndDelete_ShouldWork()
    {
        var repo = new FakeNotificationRepo(
            new Notification { Id = 1, UserId = 5, Type = "SYSTEM", Title = "T1", Message = "M1", IsRead = false },
            new Notification { Id = 2, UserId = 5, Type = "SYSTEM", Title = "T2", Message = "M2", IsRead = true });
        var service = new NotificationService(repo);

        UnreadCountResponseDto unread = await service.GetUnreadCountAsync(5);
        Assert.Equal(1, unread.UnreadCount);

        NotificationItemDto detail = await service.GetByIdAsync(5, 1);
        Assert.True(detail.IsRead);
        Assert.Equal(0, (await service.GetUnreadCountAsync(5)).UnreadCount);

        DeleteNotificationsResultDto cleared = await service.DeleteReadAsync(5);
        Assert.Equal(2, cleared.DeletedCount);
        Assert.Empty(repo.Items);
    }

    [Fact]
    public async Task ExamCollectionService_QuickAddRemoveAndClone_ShouldWork()
    {
        var col = new ExamCollection
        {
            Id = 50,
            OwnerId = 1,
            Title = "Bộ ôn Toán",
            Visibility = "PUBLIC",
            ExamCollectionItems = new List<ExamCollectionItem>
            {
                new ExamCollectionItem { CollectionId = 50, ExamId = 10, ItemOrder = 1, Exam = new Exam { Id = 10, Visibility = "PUBLIC", Title = "Đề 10" } }
            }
        };
        var repo = new FakeCollectionRepo(new HashSet<long> { 10, 11 }, col);
        var service = new ExamCollectionService(repo);

        ExamCollectionDetailDto afterAdd = await service.AddExamAsync(1, 50, new AddCollectionExamRequestDto { ExamId = 11 });
        Assert.Equal(2, afterAdd.ExamCount);

        AppException dup = await Assert.ThrowsAsync<AppException>(() =>
            service.AddExamAsync(1, 50, new AddCollectionExamRequestDto { ExamId = 11 }));
        Assert.Equal(409, dup.StatusCode);

        ExamCollectionDetailDto cloned = await service.CloneAsync(1, 50, null);
        Assert.Equal("PRIVATE", cloned.Visibility);
        Assert.Contains("Bản sao", cloned.Title);

        ExamCollectionDetailDto afterRemove = await service.RemoveExamAsync(1, 50, 10);
        Assert.Equal(1, afterRemove.ExamCount);
    }

    [Fact]
    public async Task FolderService_GetDetail_ShouldComputePathAndCounts()
    {
        var root = new Folder { Id = 1, OwnerId = 1, Level = 1, Name = "Toán", Subject = new Subject { Id = 1, Name = "Toán" } };
        var child = new Folder { Id = 2, OwnerId = 1, ParentId = 1, Level = 2, Name = "Lớp 10", GradeLevel = new GradeLevel { Id = 2, Name = "Lớp 10" } };
        var exams = new List<Exam>
        {
            new Exam { Id = 100, OwnerId = 1, FolderId = 1, Visibility = "PUBLIC" },
            new Exam { Id = 101, OwnerId = 1, FolderId = 2, Visibility = "PRIVATE" }
        };
        var service = new FolderService(new FakeFolderRepo(exams, root, child), new FakeCatalogRepo());

        FolderDetailDto detail = await service.GetDetailAsync(1, 1);
        Assert.Equal("Toán", detail.FolderPath);
        Assert.Equal(1, detail.SubfolderCount);
        Assert.Equal(1, detail.DirectExamCount);
        Assert.Equal(2, detail.TotalExamCount);
        Assert.Equal(1, detail.PublicExamCount);
    }

    [Fact]
    public async Task TrashService_RestoreAllAndEmptyTrash_ShouldWork()
    {
        DateTime deletedAt = DateTime.UtcNow.AddDays(-1);
        var folders = new List<Folder>
        {
            new Folder { Id = 1, OwnerId = 1, ParentId = null, Level = 1, Name = "Gốc", DeletedAt = deletedAt },
            new Folder { Id = 2, OwnerId = 1, ParentId = 1, Level = 2, Name = "Con", DeletedAt = deletedAt }
        };
        var exams = new List<Exam> { new Exam { Id = 10, OwnerId = 1, FolderId = 2, Title = "Đề 1", DeletedAt = deletedAt } };

        var restoreRepo = new FakeTrashRepo(folders, exams);
        BulkActionResultDto restored = await new TrashService(restoreRepo).RestoreAllAsync(1);
        Assert.Equal(3, restored.AffectedCount);
        Assert.All(folders, f => Assert.Null(f.DeletedAt));
        Assert.All(exams, e => Assert.Null(e.DeletedAt));

        folders.ForEach(f => f.DeletedAt = deletedAt);
        exams.ForEach(e => e.DeletedAt = deletedAt);
        var emptyRepo = new FakeTrashRepo(folders, exams);
        BulkActionResultDto emptied = await new TrashService(emptyRepo).EmptyTrashAsync(1);
        Assert.Equal(3, emptied.AffectedCount);
        Assert.Equal(new long[] { 10 }, emptyRepo.HardDeletedExamIds);
        Assert.Equal(new long[] { 2, 1 }, emptyRepo.RemovedFolderIds);
    }

    [Fact]
    public async Task LecturerExamService_UpdateVisibility_RejectsWithAnswers_WhenExamHasNoAnswerKey()
    {
        var examNoKey = new Exam { Id = 50, OwnerId = 1, FolderId = 1, Title = "Đề không đáp án", HasAnswerKey = false, Visibility = "PRIVATE", AnswerVisibility = "NONE" };
        var service = new LecturerExamService(new FakeLecturerExamRepo(examNoKey), new FakeFolderRepo());

        await Assert.ThrowsAsync<AppException>(() =>
            service.UpdateVisibilityAsync(1, 50, new UpdateVisibilityRequestDto { Visibility = "PUBLIC", AnswerVisibility = "WITH_ANSWERS" }));

        await service.BulkUpdateVisibilityAsync(1, new BulkVisibilityExamsRequestDto
        {
            ExamIds = new List<long> { 50 },
            Visibility = "PUBLIC",
            AnswerVisibility = "WITH_ANSWERS"
        });
        Assert.Equal("PUBLIC", examNoKey.Visibility);
        Assert.Equal("NONE", examNoKey.AnswerVisibility);
    }

    [Fact]
    public async Task LecturerExamService_MoveAndBulkMove_RejectDuplicateTitleInTargetFolder()
    {
        var sourceFolder = new Folder { Id = 10, OwnerId = 1, Level = 1, Name = "Toán 9" };
        var targetFolder = new Folder { Id = 20, OwnerId = 1, Level = 1, Name = "Chương 2" };
        var examInSource = new Exam { Id = 1, OwnerId = 1, FolderId = 10, Title = "Kiểm tra 15 phút" };
        var examInTarget = new Exam { Id = 2, OwnerId = 1, FolderId = 20, Title = "kiểm tra 15 phút" };

        var service = new LecturerExamService(
            new FakeLecturerExamRepo(examInSource, examInTarget),
            new FakeFolderRepo(sourceFolder, targetFolder));

        AppException singleEx = await Assert.ThrowsAsync<AppException>(() =>
            service.MoveAsync(1, 1, new MoveExamRequestDto { TargetFolderId = 20 }));
        Assert.Equal(409, singleEx.StatusCode);

        AppException bulkEx = await Assert.ThrowsAsync<AppException>(() =>
            service.BulkMoveAsync(1, new BulkMoveExamsRequestDto { ExamIds = new List<long> { 1 }, TargetFolderId = 20 }));
        Assert.Equal(409, bulkEx.StatusCode);
    }

    [Fact]
    public async Task TrashService_GetTrash_AutoPurgesItemsOlderThan30Days()
    {
        DateTime now = DateTime.UtcNow;
        var expiredFolder = new Folder { Id = 10, OwnerId = 1, Level = 1, Name = "Cũ", DeletedAt = now.AddDays(-35) };
        var recentFolder = new Folder { Id = 11, OwnerId = 1, Level = 1, Name = "Mới", DeletedAt = now.AddDays(-5) };
        var expiredExam = new Exam { Id = 100, OwnerId = 1, FolderId = 10, Title = "Đề cũ", DeletedAt = now.AddDays(-31) };
        var recentExam = new Exam { Id = 101, OwnerId = 1, FolderId = 11, Title = "Đề mới", DeletedAt = now.AddDays(-2) };

        var repo = new FakeTrashRepo(
            new List<Folder> { expiredFolder, recentFolder },
            new List<Exam> { expiredExam, recentExam });
        var service = new TrashService(repo);

        List<TrashItemDto> remaining = await service.GetTrashAsync(1, "ALL");

        Assert.Contains(100, repo.HardDeletedExamIds);
        Assert.DoesNotContain(101, repo.HardDeletedExamIds);
        Assert.Contains(10, repo.RemovedFolderIds);
        Assert.DoesNotContain(11, repo.RemovedFolderIds);
        Assert.Single(remaining);
        Assert.Equal(11, remaining[0].Id);
    }

    [Fact]
    public async Task LecturerExamService_RequestModerationReview_NotifiesModeratingAdmin()
    {
        var hiddenExam = new Exam { Id = 77, OwnerId = 1, FolderId = 10, Title = "Đề Toán 9", IsModeratedHidden = true, ModeratedBy = 99 };
        var visibleExam = new Exam { Id = 78, OwnerId = 1, FolderId = 10, Title = "Đề Lý 9", IsModeratedHidden = false };
        var notifRepo = new FakeNotificationRepo();
        var service = new LecturerExamService(
            new FakeLecturerExamRepo(hiddenExam, visibleExam),
            new FakeFolderRepo(),
            notifRepo);

        await service.RequestModerationReviewAsync(1, 77);

        Assert.Single(notifRepo.Items);
        Assert.Equal(99, notifRepo.Items[0].UserId);
        Assert.Equal("EXAM_MODERATION", notifRepo.Items[0].Type);
        Assert.Equal(77, notifRepo.Items[0].ReferenceId);

        await Assert.ThrowsAsync<AppException>(() => service.RequestModerationReviewAsync(1, 78));
    }

    private class FakeNotificationRepo : INotificationRepository
    {
        public List<Notification> Items { get; }
        public FakeNotificationRepo(params Notification[] items) => Items = items.ToList();

        public Task<(List<Notification> Items, int TotalItems, int UnreadCount)> GetByUserIdAsync(long userId, bool? isRead, int page, int pageSize, CancellationToken ct = default) =>
            Task.FromResult((Items, Items.Count, Items.Count(n => n.UserId == userId && !n.IsRead)));
        public Task<Notification?> GetByIdForUserAsync(long id, long userId, CancellationToken ct = default) =>
            Task.FromResult(Items.FirstOrDefault(n => n.Id == id && n.UserId == userId));
        public Task<int> GetUnreadCountAsync(long userId, CancellationToken ct = default) =>
            Task.FromResult(Items.Count(n => n.UserId == userId && !n.IsRead));
        public Task MarkAllReadAsync(long userId, DateTime readAtUtc, CancellationToken ct = default) => Task.CompletedTask;
        public void Remove(Notification notification) => Items.Remove(notification);
        public Task<int> DeleteReadByUserAsync(long userId, CancellationToken ct = default) =>
            Task.FromResult(Items.RemoveAll(n => n.UserId == userId && n.IsRead));
        public Task AddAsync(Notification notification, CancellationToken ct = default) { Items.Add(notification); return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private class FakeFolderRepo : IFolderRepository
    {
        private readonly List<Folder> _existing;
        private readonly List<Exam> _exams;
        public Folder? LastAdded { get; private set; }
        public FakeFolderRepo(params Folder[] existing) : this(new List<Exam>(), existing) { }
        public FakeFolderRepo(List<Exam> exams, params Folder[] existing)
        {
            _exams = exams;
            _existing = existing.ToList();
        }

        public Task<List<Folder>> GetActiveByOwnerAsync(long ownerId, CancellationToken ct = default) => Task.FromResult(_existing);
        public Task<Folder?> GetByIdForOwnerAsync(long id, long ownerId, bool includeDeleted = false, CancellationToken ct = default) =>
            Task.FromResult(_existing.FirstOrDefault(f => f.Id == id));
        public Task<Dictionary<long, int>> GetActiveExamCountsByOwnerAsync(long ownerId, CancellationToken ct = default) => Task.FromResult(new Dictionary<long, int>());
        public Task<List<Exam>> GetActiveExamsInFoldersAsync(long ownerId, List<long> folderIds, CancellationToken ct = default) =>
            Task.FromResult(_exams.Where(e => folderIds.Contains(e.FolderId)).ToList());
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

    [Fact]
    public async Task ExamCollectionService_AddAndUpdate_RejectDuplicateExamTitle()
    {
        var existingExam = new Exam { Id = 10, OwnerId = 1, Title = "Kiểm tra 15 phút - Chương 2", Visibility = "PUBLIC" };
        var col = new ExamCollection
        {
            Id = 50,
            OwnerId = 1,
            Title = "Thi học kỳ",
            Visibility = "PUBLIC",
            ExamCollectionItems = new List<ExamCollectionItem>
            {
                new() { Id = 1, CollectionId = 50, ExamId = 10, ItemOrder = 1, Exam = existingExam }
            }
        };

        var titles = new Dictionary<long, string>
        {
            [10] = "Kiểm tra 15 phút - Chương 2",
            [11] = "  kiểm tra 15 phút - chương 2  "
        };
        var service = new ExamCollectionService(new FakeCollectionRepo(new HashSet<long> { 10, 11 }, titles, col));

        AppException addEx = await Assert.ThrowsAsync<AppException>(() =>
            service.AddExamAsync(1, 50, new AddCollectionExamRequestDto { ExamId = 11 }));
        Assert.Equal(409, addEx.StatusCode);

        AppException updateEx = await Assert.ThrowsAsync<AppException>(() =>
            service.UpdateAsync(1, 50, new SaveCollectionRequestDto
            {
                Title = "Thi học kỳ",
                Visibility = "PUBLIC",
                ExamIds = new List<long> { 10, 11 }
            }));
        Assert.Equal(409, updateEx.StatusCode);
    }

    private class FakeCollectionRepo : IExamCollectionRepository
    {
        private readonly HashSet<long> _publicIds;
        private readonly List<ExamCollection> _collections;
        private readonly Dictionary<long, string> _titles;
        private long _nextId = 100;

        public FakeCollectionRepo(HashSet<long> publicIds, params ExamCollection[] collections)
            : this(publicIds, null, collections) { }

        public FakeCollectionRepo(HashSet<long> publicIds, Dictionary<long, string>? titles, params ExamCollection[] collections)
        {
            _publicIds = publicIds;
            _titles = titles ?? new Dictionary<long, string>();
            _collections = collections.ToList();
        }

        public Task<List<ExamCollection>> GetActiveByOwnerAsync(long ownerId, CancellationToken ct = default) =>
            Task.FromResult(_collections.Where(c => c.OwnerId == ownerId && c.DeletedAt == null).ToList());
        public Task<ExamCollection?> GetByIdForOwnerAsync(long id, long ownerId, bool includeItems = false, CancellationToken ct = default) =>
            Task.FromResult(_collections.FirstOrDefault(c => c.Id == id && c.OwnerId == ownerId && c.DeletedAt == null));
        public Task<List<Exam>> GetPublicExamsByIdsForOwnerAsync(long ownerId, List<long> examIds, CancellationToken ct = default) =>
            Task.FromResult(examIds.Where(id => _publicIds.Contains(id)).Select(id => new Exam
            {
                Id = id,
                Title = _titles.TryGetValue(id, out string? t) ? t : $"Exam {id}",
                Visibility = "PUBLIC"
            }).ToList());
        public Task AddAsync(ExamCollection collection, CancellationToken ct = default)
        {
            if (collection.Id == 0) collection.Id = _nextId++;
            _collections.Add(collection);
            return Task.CompletedTask;
        }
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
        public Task<UnreadCountResponseDto> GetUnreadCountAsync(long userId, CancellationToken ct = default) =>
            Task.FromResult(new UnreadCountResponseDto());
        public Task<NotificationItemDto> GetByIdAsync(long userId, long notificationId, CancellationToken ct = default) =>
            Task.FromResult(new NotificationItemDto { Id = notificationId });
        public Task MarkAsReadAsync(long userId, long notificationId, CancellationToken ct = default) => Task.CompletedTask;
        public Task MarkAllAsReadAsync(long userId, CancellationToken ct = default) => Task.CompletedTask;
        public Task DeleteAsync(long userId, long notificationId, CancellationToken ct = default) => Task.CompletedTask;
        public Task<DeleteNotificationsResultDto> DeleteReadAsync(long userId, CancellationToken ct = default) =>
            Task.FromResult(new DeleteNotificationsResultDto());
        public Task CreateAsync(long userId, string type, string title, string message, string? referenceType = null, long? referenceId = null, CancellationToken ct = default)
        {
            LastUserId = userId;
            LastType = type;
            return Task.CompletedTask;
        }
    }

    private class FakeTrashRepo : ITrashRepository
    {
        private readonly List<Folder> _folders;
        private readonly List<Exam> _exams;
        public List<long> HardDeletedExamIds { get; } = new();
        public List<long> RemovedFolderIds { get; } = new();

        public FakeTrashRepo(List<Folder> folders, List<Exam> exams)
        {
            _folders = folders;
            _exams = exams;
        }

        public Task<List<Folder>> GetDeletedFoldersAsync(long ownerId, CancellationToken ct = default) =>
            Task.FromResult(_folders.Where(f => !RemovedFolderIds.Contains(f.Id)).ToList());
        public Task<List<Exam>> GetDeletedExamsAsync(long ownerId, CancellationToken ct = default) =>
            Task.FromResult(_exams.Where(e => !HardDeletedExamIds.Contains(e.Id)).ToList());
        public Task<List<ExamCollection>> GetDeletedCollectionsAsync(long ownerId, CancellationToken ct = default) => Task.FromResult(new List<ExamCollection>());
        public Task<Folder?> GetDeletedFolderByIdAsync(long id, long ownerId, CancellationToken ct = default) => Task.FromResult(_folders.FirstOrDefault(f => f.Id == id && !RemovedFolderIds.Contains(f.Id)));
        public Task<Exam?> GetDeletedExamByIdAsync(long id, long ownerId, CancellationToken ct = default) => Task.FromResult(_exams.FirstOrDefault(e => e.Id == id && !HardDeletedExamIds.Contains(e.Id)));
        public Task<ExamCollection?> GetDeletedCollectionByIdAsync(long id, long ownerId, CancellationToken ct = default) => Task.FromResult<ExamCollection?>(null);
        public Task<bool> FolderExistsActiveAsync(long folderId, long ownerId, CancellationToken ct = default) => Task.FromResult(false);
        public Task HardDeleteExamAsync(long examId, CancellationToken ct = default) { HardDeletedExamIds.Add(examId); return Task.CompletedTask; }
        public void RemoveFolder(Folder folder) => RemovedFolderIds.Add(folder.Id);
        public void RemoveCollection(ExamCollection collection) { }
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private class FakeLecturerExamRepo : ILecturerExamRepository
    {
        private readonly List<Exam> _exams;
        public FakeLecturerExamRepo(params Exam[] exams) => _exams = exams.ToList();

        public Task<List<Exam>> GetActiveByOwnerAsync(long ownerId, CancellationToken ct = default) =>
            Task.FromResult(_exams.Where(e => e.OwnerId == ownerId && e.DeletedAt == null).ToList());
        public Task<Exam?> GetByIdForOwnerAsync(long id, long ownerId, bool includeQuestions = false, CancellationToken ct = default) =>
            Task.FromResult(_exams.FirstOrDefault(e => e.Id == id && e.OwnerId == ownerId && e.DeletedAt == null));
        public Task<List<Exam>> GetByIdsForOwnerAsync(List<long> ids, long ownerId, CancellationToken ct = default) =>
            Task.FromResult(_exams.Where(e => ids.Contains(e.Id) && e.OwnerId == ownerId && e.DeletedAt == null).ToList());
        public Task<Dictionary<long, double>> GetAverageScoresByExamIdsAsync(List<long> examIds, CancellationToken ct = default) =>
            Task.FromResult(new Dictionary<long, double>());
        public Task<List<AttemptAnswer>> GetSubmittedAnswersByExamIdAsync(long examId, CancellationToken ct = default) =>
            Task.FromResult(new List<AttemptAnswer>());
        public Task AddAsync(Exam exam, CancellationToken ct = default) { _exams.Add(exam); return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }
}
