using ExamFlow.Application.Common;
using ExamFlow.Infrastructure.DbContext;
using ExamFlow.Infrastructure.Implement.Repositories;
using ExamFlow.Infrastructure.Implement.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Tests;

public sealed class StudentInsightsServiceTests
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
            VALUES (99, 'Giáo viên', 'gv@examflow.edu.vn', 'LECTURER', 'ACTIVE', 1, '2026-01-01', '2026-01-01');
            """);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO subjects
                (id, name, is_hidden, created_by, created_at, updated_at)
            VALUES (1, 'Toán', 0, 99, '2026-01-01', '2026-01-01');
            """);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO folders
                (id, owner_id, level, subject_id, name, sort_order,
                 created_at, updated_at)
            VALUES (1, 99, 0, 1, 'Toán', 0, '2026-01-01', '2026-01-01');
            """);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO exams
                (id, owner_id, folder_id, title, material_type, source_file_type,
                 default_paper_size, visibility, answer_visibility, has_answer_key,
                 question_count, qr_enabled_on_print, is_moderated_hidden,
                 pdf_download_count, online_attempt_count, created_at, updated_at)
            VALUES
                (1, 99, 1, 'Đề Toán', 'EXAM', 'TEXT', 'A4', 'PUBLIC',
                 'WITH_ANSWERS', 1, 2, 0, 0, 0, 0, '2026-01-01', '2026-01-01'),
                (2, 99, 1, 'Đề Ẩn', 'EXAM', 'TEXT', 'A4', 'PRIVATE',
                 'WITH_ANSWERS', 1, 2, 0, 0, 0, 0, '2026-01-01', '2026-01-01');
            """);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE VIEW v_public_library_exams AS
            SELECT e.id AS exam_id, e.title, e.material_type, e.default_paper_size,
                   e.answer_visibility, e.has_answer_key, e.question_count,
                   e.share_slug, e.pdf_download_count, e.online_attempt_count,
                   e.created_at, e.updated_at, e.owner_id AS lecturer_id,
                   u.full_name AS lecturer_name, f.subject_id,
                   s.name AS subject_name, f.grade_level_id,
                   NULL AS grade_level_name
            FROM exams e
            JOIN users u ON u.id = e.owner_id
            JOIN folders f ON f.id = e.folder_id
            JOIN subjects s ON s.id = f.subject_id;
            """);
        return (connection, db);
    }

    [Fact]
    public async Task NestedFoldersShareRootSubjectForStatisticsAndHistory()
    {
        var (connection, db) = await CreateDbAsync();
        await using (connection)
        await using (db)
        {
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO folders (id, owner_id, parent_id, level, name, sort_order, created_at, updated_at)
                VALUES (2, 99, 1, 2, 'Grade', 0, '2026-01-01', '2026-01-01'),
                       (3, 99, 2, 3, 'Chapter', 0, '2026-01-01', '2026-01-01'),
                       (4, 99, 3, 3, 'Lesson', 0, '2026-01-01', '2026-01-01');
                UPDATE exams SET folder_id = 4 WHERE id = 1;
                INSERT INTO exam_attempts (student_id, exam_id, attempt_mode, is_shuffled, status,
                    total_questions, correct_count, score_percentage, started_at, submitted_at)
                VALUES (10, 1, 'ONLINE', 0, 'SUBMITTED', 2, 2, 100, '2026-01-01', '2026-01-01'),
                       (10, 2, 'ONLINE', 0, 'SUBMITTED', 6, 0, 0, '2026-01-02', '2026-01-02');
                """);
            var repository = new StudentInsightsRepository(db);
            var stats = Assert.Single(await repository.GetSubjectStatsAsync(10));
            Assert.Equal(1, stats.SubjectId);
            Assert.Equal(2, stats.GradedAttempts);
            Assert.Equal(25, stats.CorrectRate);
            Assert.Equal(50, stats.AverageScore);
            Assert.Equal(2, (await repository.GetAttemptsAsync(10, 1, "ONLINE", 1, 10)).Total);
            Assert.Empty((await repository.GetAttemptsAsync(10, 2, "ONLINE", 1, 10)).Items);
        }
    }

    [Fact]
    public async Task StatsIncludeOnlySubmittedGradedOnlineAttemptsOfCurrentStudent()
    {
        var (connection, db) = await CreateDbAsync();
        await using (connection)
        await using (db)
        {
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO exam_attempts
                    (student_id, exam_id, attempt_mode, is_shuffled, status,
                     total_questions, correct_count, score_percentage,
                     started_at, submitted_at)
                VALUES
                    (10, 1, 'ONLINE', 0, 'SUBMITTED', 2, 2, 100, '2026-01-01', '2026-01-01'),
                    (10, 1, 'ONLINE', 0, 'SUBMITTED', 2, 0, 0, '2026-01-02', '2026-01-02'),
                    (10, 1, 'OFFLINE_CHECK', 0, 'SUBMITTED', 2, 2, 100, '2026-01-03', '2026-01-03'),
                    (10, 1, 'ONLINE', 0, 'IN_PROGRESS', 2, NULL, NULL, '2026-01-04', NULL),
                    (10, 1, 'ONLINE', 0, 'SUBMITTED', 2, NULL, NULL, '2026-01-05', '2026-01-05'),
                    (11, 1, 'ONLINE', 0, 'SUBMITTED', 2, 2, 100, '2026-01-06', '2026-01-06');
                """);

            var insights = new StudentInsightsService(
                new StudentInsightsRepository(db),
                new StudentBookmarksService(new StudentBookmarksRepository(db)));
            var stats = await insights.GetStatsAsync(10, CancellationToken.None);

            var subject = Assert.Single(stats);
            Assert.Equal(2, subject.GradedAttempts);
            Assert.Equal(2, subject.CorrectAnswers);
            Assert.Equal(4, subject.TotalQuestions);
            Assert.Equal(50, subject.CorrectRate);
            Assert.Equal(50, subject.AverageScore);
            var filtered = await insights.GetStatsAsync(10, new DateTime(2026, 1, 1),
                new DateTime(2026, 1, 2), CancellationToken.None);
            Assert.Equal(0, Assert.Single(filtered).AverageScore);
        }
    }

    [Fact]
    public async Task ReturnsAttemptsHistoryDetailWithSavedOrderAndDashboardLimits()
    {
        var (connection, db) = await CreateDbAsync();
        await using (connection)
        await using (db)
        {
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO exam_attempts
                    (id, student_id, exam_id, attempt_mode, is_shuffled,
                     question_order_snapshot, status, total_questions,
                     correct_count, score_percentage, started_at, submitted_at)
                VALUES
                    (1, 10, 1, 'ONLINE', 1, '{{"Order":[102,101]}}', 'SUBMITTED', 2, 2, 100, '2026-01-01', '2026-01-01'),
                    (2, 10, 1, 'ONLINE', 0, '{{"Order":[101,102]}}', 'SUBMITTED', 2, 1, 50, '2026-01-02', '2026-01-02'),
                    (3, 10, 2, 'OFFLINE_CHECK', 0, '{{"Order":[101,102]}}', 'SUBMITTED', 2, 2, 100, '2026-01-03', '2026-01-03'),
                    (4, 10, 1, 'ONLINE', 0, '{{"Order":[101,102]}}', 'SUBMITTED', 2, 2, 100, '2026-01-04', '2026-01-04'),
                    (5, 10, 1, 'ONLINE', 0, '{{"Order":[101,102]}}', 'SUBMITTED', 2, 1, 50, '2026-01-05', '2026-01-05'),
                    (6, 10, 1, 'ONLINE', 0, '{{"Order":[101,102]}}', 'SUBMITTED', 2, 2, 100, '2026-01-06', '2026-01-06'),
                    (7, 10, 1, 'ONLINE', 0, '{{"Order":[101,102]}}', 'IN_PROGRESS', 2, NULL, NULL, '2026-01-07', NULL),
                    (8, 11, 1, 'ONLINE', 0, '{{"Order":[101,102]}}', 'SUBMITTED', 2, 2, 100, '2026-01-08', '2026-01-08');
                """);
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO attempt_answers (id, attempt_id, question_id, is_correct)
                VALUES
                    (1, 1, 101, 1),
                    (2, 1, 102, 1),
                    (3, 3, 101, 1);
                """);
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO attempt_answer_options (id, attempt_answer_id, selected_option_id)
                VALUES
                    (1, 1, 201),
                    (2, 2, 203),
                    (3, 3, 201);
                """);
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO exam_bookmarks (student_id, exam_id, created_at)
                VALUES (10, 1, '2026-01-01');
                """);

            var insights = new StudentInsightsService(
                new StudentInsightsRepository(db),
                new StudentBookmarksService(new StudentBookmarksRepository(db)));

            var history = await insights.GetAttemptsAsync(10, 1, "ONLINE", 1, 20, CancellationToken.None);
            Assert.Equal(6, history.Items.Count);
            var searched = await insights.SearchAttemptsAsync(10, null, "ONLINE", "Toán",
                new DateTime(2026, 1, 4), new DateTime(2026, 1, 5), 1, 20, CancellationToken.None);
            Assert.Equal(2, searched.Pagination.TotalItems);
            Assert.All(searched.Items, a => Assert.Equal(1, a.ExamId));
            var drafts = await insights.GetInProgressAsync(10, CancellationToken.None);
            Assert.Equal(7, Assert.Single(drafts).AttemptId);
            var allHistory = await insights.GetAttemptsAsync(10, null, null, 1, 20, CancellationToken.None);
            var hiddenHistory = Assert.Single(allHistory.Items.Where(a => a.AttemptId == 3));
            Assert.Equal("Đề không còn khả dụng", hiddenHistory.ExamTitle);
            Assert.Null(hiddenHistory.CorrectCount);
            Assert.Null(hiddenHistory.ScorePercentage);
            await Assert.ThrowsAsync<AppException>(() =>
                insights.GetAttemptsAsync(10, null, "INVALID", 1, 20, CancellationToken.None));

            // Attempt 1 preserves saved order [102, 101] for both QuestionOrder and Answers
            var detail = await insights.GetAttemptAsync(10, 1, CancellationToken.None);
            Assert.Equal(new long[] { 102, 101 }, detail.QuestionOrder);
            Assert.Equal(new long[] { 102, 101 }, detail.Answers.Select(a => a.QuestionId).ToArray());
            Assert.Equal(100, detail.Attempt.ScorePercentage);

            // Attempt 3 on PRIVATE exam hides exam title and answer correctness
            var hiddenDetail = await insights.GetAttemptAsync(10, 3, CancellationToken.None);
            Assert.Equal("Đề không còn khả dụng", hiddenDetail.Attempt.ExamTitle);
            Assert.Null(hiddenDetail.Attempt.ScorePercentage);
            Assert.Null(hiddenDetail.Attempt.CorrectCount);
            Assert.All(hiddenDetail.Answers, a => Assert.Null(a.IsCorrect));

            var inProgressEx = await Assert.ThrowsAsync<AppException>(() =>
                insights.GetAttemptAsync(10, 7, CancellationToken.None));
            Assert.Equal(409, inProgressEx.StatusCode);

            var forbiddenEx = await Assert.ThrowsAsync<AppException>(() =>
                insights.GetAttemptAsync(10, 8, CancellationToken.None));
            Assert.Equal(403, forbiddenEx.StatusCode);

            // Dashboard limits recent attempts to 5 and calculates average across all 6 submitted attempts
            var dashboard = await insights.GetDashboardAsync(10, CancellationToken.None);
            Assert.Equal(6, dashboard.CompletedAttempts);
            Assert.Equal(83.33m, dashboard.AverageScore);
            Assert.Equal(5, dashboard.RecentAttempts.Count);
            Assert.Single(dashboard.RecentBookmarks);

            // Student with no attempts gets 0 and null average
            var emptyDashboard = await insights.GetDashboardAsync(999, CancellationToken.None);
            Assert.Equal(0, emptyDashboard.CompletedAttempts);
            Assert.Null(emptyDashboard.AverageScore);
        }
    }
}
