using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Infrastructure.DbContext;
using ExamFlow.Infrastructure.Implement.Repositories;
using ExamFlow.Infrastructure.Implement.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Tests;

public sealed class StudentLibraryServiceTests
{
    private static async Task<(SqliteConnection Connection, ExamFlowDbContext Db)> CreateDbAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ExamFlowDbContext>()
            .UseSqlite(connection).Options;
        var db = new ExamFlowDbContext(options);
        await db.Database.EnsureCreatedAsync();
        await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys=OFF");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO users
                (id, full_name, email, role, status, token_version, created_at, updated_at)
            VALUES
                (99, 'Thầy Minh', 'minh@examflow.edu.vn', 'LECTURER', 'ACTIVE', 1, '2026-01-01', '2026-01-01'),
                (98, 'Cô Lan', 'lan@examflow.edu.vn', 'LECTURER', 'ACTIVE', 1, '2026-01-01', '2026-01-01');
            """);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO subjects
                (id, name, is_hidden, created_by, created_at, updated_at)
            VALUES
                (1, 'Toán', 0, 99, '2026-01-01', '2026-01-01'),
                (2, 'Vật Lý', 0, 99, '2026-01-01', '2026-01-01');
            """);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO grade_levels
                (id, name, is_hidden, sort_order, created_by, created_at, updated_at)
            VALUES
                (1, 'Lớp 10', 0, 1, 99, '2026-01-01', '2026-01-01'),
                (2, 'Lớp 11', 0, 2, 99, '2026-01-01', '2026-01-01');
            """);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO folders
                (id, owner_id, level, subject_id, grade_level_id, name, sort_order, created_at, updated_at)
            VALUES
                (99, 99, 0, 1, 1, 'Toán 10', 0, '2026-01-01', '2026-01-01'),
                (98, 98, 0, 2, 2, 'Lý 11', 0, '2026-01-01', '2026-01-01');
            """);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO exams
                (id, owner_id, folder_id, title, material_type, source_file_type,
                 default_paper_size, visibility, answer_visibility, has_answer_key,
                 question_count, qr_enabled_on_print, is_moderated_hidden,
                 pdf_download_count, online_attempt_count, deleted_at, created_at, updated_at)
            VALUES
                (1, 99, 99, 'Đề công khai Toán', 'EXAM', 'TEXT', 'A4', 'PUBLIC',
                 'WITH_ANSWERS', 1, 2, 0, 0, 0, 5, NULL, '2026-01-01', '2026-01-02'),
                (2, 99, 99, 'Đề riêng tư', 'EXAM', 'TEXT', 'A4', 'PRIVATE',
                 'NONE', 0, 2, 0, 0, 0, 0, NULL, '2026-01-01', '2026-01-01'),
                (3, 98, 98, 'Bài tập Vật Lý', 'WORKSHEET', 'TEXT', 'A4', 'PUBLIC',
                 'NONE', 0, 3, 0, 0, 0, 12, NULL, '2026-01-01', '2026-01-03'),
                (4, 99, 99, 'Đề bị ẩn kiểm duyệt', 'EXAM', 'TEXT', 'A4', 'PUBLIC',
                 'WITH_ANSWERS', 1, 2, 0, 1, 0, 20, NULL, '2026-01-01', '2026-01-04'),
                (5, 99, 99, 'Đề đã xóa mềm', 'EXAM', 'TEXT', 'A4', 'PUBLIC',
                 'WITH_ANSWERS', 1, 2, 0, 0, 0, 30, '2026-01-05', '2026-01-01', '2026-01-05');
            """);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE VIEW v_public_library_exams AS
            SELECT e.id AS exam_id, e.title, e.material_type, e.default_paper_size,
                   e.answer_visibility, e.has_answer_key, e.question_count,
                   e.share_slug, e.pdf_download_count, e.online_attempt_count,
                   e.created_at, e.updated_at, e.owner_id AS lecturer_id,
                   u.full_name AS lecturer_name, f.subject_id,
                   s.name AS subject_name, f.grade_level_id,
                   g.name AS grade_level_name
            FROM exams e
            JOIN users u ON u.id = e.owner_id
            JOIN folders f ON f.id = e.folder_id
            JOIN subjects s ON s.id = f.subject_id
            LEFT JOIN grade_levels g ON g.id = f.grade_level_id;
            """);
        return (connection, db);
    }

    [Fact]
    public async Task SeparatesBookmarksByStudentAndHidesPrivateExam()
    {
        var (connection, db) = await CreateDbAsync();
        await using (connection)
        await using (db)
        {
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO exam_bookmarks (student_id, exam_id, created_at)
                VALUES (10, 1, '2026-01-01');
                """);

            var service = new StudentLibraryService(new StudentLibraryRepository(db));
            var owner = await service.GetExamAsync(10, 1, CancellationToken.None);
            var other = await service.GetExamAsync(11, 1, CancellationToken.None);

            Assert.True(owner.Exam.IsBookmarked);
            Assert.False(other.Exam.IsBookmarked);
            await Assert.ThrowsAsync<AppException>(() =>
                service.GetExamAsync(10, 2, CancellationToken.None));

            var bookmarks = new StudentBookmarksService(new StudentBookmarksRepository(db));
            await bookmarks.SaveAsync(11, 1, CancellationToken.None);
            await bookmarks.SaveAsync(11, 1, CancellationToken.None);
            await bookmarks.DeleteAsync(10, 1, CancellationToken.None);

            Assert.Equal(1, await db.ExamBookmarks.CountAsync());
            Assert.True(await db.ExamBookmarks.AnyAsync(b => b.StudentId == 11));
            Assert.Equal(5, await db.Exams.CountAsync());

            await Assert.ThrowsAsync<AppException>(() =>
                bookmarks.SaveAsync(11, 2, CancellationToken.None));

            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO exam_questions
                    (id, exam_id, question_order, question_type, content,
                     created_at, updated_at)
                VALUES (101, 1, 1, 'SINGLE_CHOICE', 'Câu hỏi',
                    '2026-01-01', '2026-01-01');
                """);
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO question_options
                    (id, question_id, option_order, option_label, content, is_correct)
                VALUES (201, 101, 1, 'A', 'Đúng', 1),
                       (202, 101, 2, 'B', 'Sai', 0);
                """);
            var preview = await service.GetExamAsync(10, 1, CancellationToken.None);
            Assert.Equal(2, preview.Questions.Single().Options.Count);
            Assert.DoesNotContain("isCorrect", System.Text.Json.JsonSerializer.Serialize(preview),
                StringComparison.OrdinalIgnoreCase);
            var reports = new StudentErrorReportsService(new StudentErrorReportsRepository(db));
            var reportRequest = new CreateStudentErrorReportDto
            {
                ReportScope = "EXAM_CONTENT",
                Category = "WRONG_ANSWER",
                Description = "Cần kiểm tra đáp án",
                ExamId = 1,
                QuestionId = 101
            };
            var first = await reports.CreateAsync(10, reportRequest, CancellationToken.None);
            var duplicate = await Assert.ThrowsAsync<AppException>(() =>
                reports.CreateAsync(10, reportRequest, CancellationToken.None));
            Assert.Equal("BR16_DUPLICATE_PENDING_REPORT", duplicate.Code);
            await reports.CreateAsync(11, reportRequest, CancellationToken.None);
            await db.ExamErrorReports.Where(r => r.Id == first.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.Status, "RESOLVED"));
            await reports.CreateAsync(10, reportRequest, CancellationToken.None);
        }
    }

    [Fact]
    public async Task FiltersAndSortsPublicLibraryExamsAndCollections()
    {
        var (connection, db) = await CreateDbAsync();
        await using (connection)
        await using (db)
        {
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO exam_bookmarks (student_id, exam_id, created_at)
                VALUES (10, 1, '2026-01-02'), (10, 2, '2026-01-02');
                """);
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO exam_collections
                    (id, owner_id, subject_id, grade_level_id, title, description, visibility, created_at, updated_at)
                VALUES
                    (1, 99, 1, 1, 'Bộ đề Toán 10', 'Mô tả', 'PUBLIC', '2026-01-01', '2026-01-02'),
                    (2, 99, 1, 1, 'Bộ đề Riêng tư', NULL, 'PRIVATE', '2026-01-01', '2026-01-03');
                """);
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO exam_collection_items (id, collection_id, exam_id, item_order, created_at)
                VALUES
                    (1, 1, 3, 1, '2026-01-01'),
                    (2, 1, 2, 2, '2026-01-01'),
                    (3, 1, 1, 3, '2026-01-01');
                """);

            var library = new StudentLibraryService(new StudentLibraryRepository(db));

            var allPublic = await library.GetExamsAsync(
                10, new StudentLibraryQueryDto { Sort = "popular" }, CancellationToken.None);
            Assert.Equal(2, allPublic.Items.Count);
            Assert.Equal(new long[] { 3, 1 }, allPublic.Items.Select(x => x.Id).ToArray());
            Assert.False(allPublic.Items[0].IsBookmarked);
            Assert.True(allPublic.Items[1].IsBookmarked);
            var meta = Assert.IsType<StudentLibraryMetaDto>(allPublic.Meta);
            Assert.Equal(2, meta.Subjects.Count);
            Assert.Equal(2, meta.GradeLevels.Count);

            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO exam_questions
                    (id, exam_id, question_order, question_type, content, explanation, created_at, updated_at)
                VALUES (101, 1, 1, 'SINGLE_CHOICE', '1+1?', 'Bằng 2', '2026-01-01', '2026-01-01');
                INSERT INTO question_options (id, question_id, option_order, option_label, content, is_correct)
                VALUES (201, 101, 1, 'A', '2', 1);
                """);
            var detail = await library.GetExamAsync(10, 1, CancellationToken.None);
            Assert.Single(detail.Questions);
            var detailJson = System.Text.Json.JsonSerializer.Serialize(detail);
            Assert.DoesNotContain("isCorrect", detailJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("explanation", detailJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("rawSourceText", detailJson, StringComparison.OrdinalIgnoreCase);

            var filtered = await library.GetExamsAsync(
                10,
                new StudentLibraryQueryDto
                {
                    SubjectId = 2,
                    GradeLevelId = 2,
                    HasAnswerKey = false,
                    Q = "Vật Lý",
                    LecturerName = "Cô Lan"
                },
                CancellationToken.None);
            var single = Assert.Single(filtered.Items);
            Assert.Equal(3, single.Id);

            await Assert.ThrowsAsync<AppException>(() =>
                library.GetExamsAsync(10, new StudentLibraryQueryDto { Sort = "bad" }, CancellationToken.None));
            await Assert.ThrowsAsync<AppException>(() =>
                library.GetExamsAsync(10, new StudentLibraryQueryDto { Page = 0 }, CancellationToken.None));

            var collections = await library.GetCollectionsAsync(
                new StudentLibraryQueryDto { SubjectId = 1, Sort = "title" }, CancellationToken.None);
            var col = Assert.Single(collections.Items);
            Assert.Equal(1, col.Id);
            Assert.Equal(2, col.ExamCount);

            var colDetail = await library.GetCollectionAsync(10, 1, CancellationToken.None);
            Assert.Equal(new long[] { 3, 1 }, colDetail.Exams.Select(e => e.Id).ToArray());

            var privateColEx = await Assert.ThrowsAsync<AppException>(() =>
                library.GetCollectionAsync(10, 2, CancellationToken.None));
            Assert.Equal(404, privateColEx.StatusCode);

            var bookmarks = new StudentBookmarksService(new StudentBookmarksRepository(db));
            var saved = await bookmarks.GetAsync(10, 1, 1, 20, CancellationToken.None);
            Assert.Single(saved.Items);
            Assert.Equal(1, saved.Items[0].Id);
        }
    }

    [Fact]
    public async Task ValidatesViolationAndSystemErrorReports()
    {
        var (connection, db) = await CreateDbAsync();
        await using (connection)
        await using (db)
        {
            var reports = new StudentErrorReportsService(new StudentErrorReportsRepository(db));

            var created = await reports.CreateAsync(10, new CreateStudentErrorReportDto
            {
                ReportScope = "VIOLATION_OR_SYSTEM",
                Category = "SYSTEM_BUG",
                Description = "Lỗi hiển thị công thức",
                ExamId = 1
            }, CancellationToken.None);
            Assert.Equal("PENDING", created.Status);
            Assert.Null(created.QuestionId);

            var badQuestion = await Assert.ThrowsAsync<AppException>(() =>
                reports.CreateAsync(10, new CreateStudentErrorReportDto
                {
                    ReportScope = "VIOLATION_OR_SYSTEM",
                    Category = "SYSTEM_BUG",
                    Description = "Sai phạm vi",
                    ExamId = 1,
                    QuestionId = 101
                }, CancellationToken.None));
            Assert.Equal(400, badQuestion.StatusCode);

            var privateExam = await Assert.ThrowsAsync<AppException>(() =>
                reports.CreateAsync(10, new CreateStudentErrorReportDto
                {
                    ReportScope = "VIOLATION_OR_SYSTEM",
                    Category = "COPYRIGHT",
                    Description = "Vi phạm",
                    ExamId = 2
                }, CancellationToken.None));
            Assert.Equal(404, privateExam.StatusCode);

            var badScope = await Assert.ThrowsAsync<AppException>(() =>
                reports.CreateAsync(10, new CreateStudentErrorReportDto
                {
                    ReportScope = "UNKNOWN",
                    Category = "OTHER",
                    Description = "Test"
                }, CancellationToken.None));
            Assert.Equal(400, badScope.StatusCode);

            await reports.CreateAsync(11, new CreateStudentErrorReportDto
            {
                ReportScope = "VIOLATION_OR_SYSTEM",
                Category = "OTHER",
                Description = "Báo cáo của sinh viên khác"
            }, CancellationToken.None);

            var myReports = await reports.GetAsync(10, CancellationToken.None);
            var reportItem = Assert.Single(myReports);
            Assert.Equal(created.Id, reportItem.Id);
            Assert.Equal("Đề công khai Toán", reportItem.ExamTitle);
            var forbiddenWithdraw = await Assert.ThrowsAsync<AppException>(() =>
                reports.WithdrawAsync(11, created.Id, CancellationToken.None));
            Assert.Equal(404, forbiddenWithdraw.StatusCode);
            await reports.WithdrawAsync(10, created.Id, CancellationToken.None);
            Assert.Equal("WITHDRAWN", Assert.Single(await reports.GetAsync(10, CancellationToken.None)).Status);
        }
    }
}
