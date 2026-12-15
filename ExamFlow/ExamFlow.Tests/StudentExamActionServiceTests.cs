using System.Data;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using ExamFlow.Infrastructure.Implement.Repositories;
using ExamFlow.Infrastructure.Implement.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Tests;

public sealed class StudentExamActionServiceTests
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
            INSERT INTO exams
                (id, owner_id, folder_id, title, material_type, source_file_type,
                 default_paper_size, visibility, answer_visibility, has_answer_key,
                 question_count, qr_enabled_on_print, is_moderated_hidden,
                 pdf_download_count, online_attempt_count, created_at, updated_at)
            VALUES
                (1, 99, 99, 'Đề Toán', 'EXAM', 'TEXT', 'A4', 'PUBLIC',
                 'WITH_ANSWERS', 1, 2, 0, 0, 0, 0, '2026-01-01', '2026-01-01'),
                (2, 99, 99, 'Đề khác', 'EXAM', 'TEXT', 'A4', 'PUBLIC',
                 'ONLY_EXAM', 0, 1, 0, 0, 0, 0, '2026-01-01', '2026-01-01'),
                (3, 99, 99, 'Đề rỗng', 'EXAM', 'TEXT', 'A4', 'PUBLIC',
                 'WITH_ANSWERS', 1, 0, 0, 0, 0, 0, '2026-01-01', '2026-01-01');
            """);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO exam_questions
                (id, exam_id, question_order, question_type, content,
                 explanation, created_at, updated_at)
            VALUES
                (101, 1, 1, 'SINGLE_CHOICE', '2 + 2?', 'Bằng 4', '2026-01-01', '2026-01-01'),
                (102, 1, 2, 'MULTIPLE_CHOICE', 'Số chẵn?', '2 và 4', '2026-01-01', '2026-01-01'),
                (103, 2, 1, 'SINGLE_CHOICE', '1 + 1?', NULL, '2026-01-01', '2026-01-01');
            """);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO question_options
                (id, question_id, option_order, option_label, content, is_correct)
            VALUES
                (201, 101, 1, 'A', '4', 1),
                (202, 101, 2, 'B', '5', 0),
                (203, 102, 1, 'A', '2', 1),
                (204, 102, 2, 'B', '3', 0),
                (205, 102, 3, 'C', '4', 1),
                (206, 103, 1, 'A', '2', 1);
            """);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE VIEW v_public_library_exams AS
            SELECT id AS exam_id, title, material_type, default_paper_size,
                   answer_visibility, has_answer_key, question_count,
                   NULL AS share_slug, pdf_download_count, online_attempt_count,
                   created_at, updated_at, owner_id AS lecturer_id,
                   'Giảng viên' AS lecturer_name, 1 AS subject_id,
                   'Toán' AS subject_name, NULL AS grade_level_id,
                   NULL AS grade_level_name
            FROM exams WHERE visibility = 'PUBLIC';
            """);
        return (connection, db);
    }

    [Fact]
    public async Task StartsWithoutAnswerLeakAndSubmitsExactlyOnce()
    {
        var (connection, db) = await CreateDbAsync();
        await using (connection)
        await using (db)
        {
            var service = new StudentExamActionService(
                new StudentExamActionRepository(db),
                new UnusedPdfService());

            await Assert.ThrowsAsync<NotSupportedException>(() =>
                service.ExportPdfAsync(10, 1,
                    new ExportStudentExamPdfDto { PaperSize = "A4" }, CancellationToken.None));
            Assert.Equal(0, await db.Exams.Where(e => e.Id == 1).Select(e => e.PdfDownloadCount).SingleAsync());

            var started = await service.StartAsync(10,
                new StartStudentAttemptDto { ExamId = 1 }, CancellationToken.None);
            var json = System.Text.Json.JsonSerializer.Serialize(started);
            Assert.DoesNotContain("isCorrect", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("explanation", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("rawSourceText", json, StringComparison.OrdinalIgnoreCase);

            var request = new SubmitStudentAttemptDto
            {
                Answers =
                [
                    new StudentAnswerInputDto { QuestionId = 101, SelectedOptionIds = [201] },
                    new StudentAnswerInputDto { QuestionId = 102, SelectedOptionIds = [203, 205] }
                ]
            };
            var submitted = await service.SubmitAsync(10, started.AttemptId,
                "same-request-key", request, CancellationToken.None);
            var replay = await service.SubmitAsync(10, started.AttemptId,
                "same-request-key", request, CancellationToken.None);

            Assert.Equal(100, submitted.ScorePercentage);
            Assert.Equal(submitted.ScorePercentage, replay.ScorePercentage);
            Assert.Equal(2, await db.AttemptAnswers.CountAsync());
            Assert.Equal(1, await db.Exams.Where(e => e.Id == 1).Select(e => e.OnlineAttemptCount).SingleAsync());

            // Different key or different payload on already-submitted attempt must return 409
            var diffKey = await Assert.ThrowsAsync<AppException>(() =>
                service.SubmitAsync(10, started.AttemptId, "other-request-key", request, CancellationToken.None));
            Assert.Equal(409, diffKey.StatusCode);

            var diffPayload = new SubmitStudentAttemptDto
            {
                Answers = [new StudentAnswerInputDto { QuestionId = 101, SelectedOptionIds = [202] }]
            };
            var diffPayloadEx = await Assert.ThrowsAsync<AppException>(() =>
                service.SubmitAsync(10, started.AttemptId, "same-request-key", diffPayload, CancellationToken.None));
            Assert.Equal(409, diffPayloadEx.StatusCode);

            // Other student cannot submit someone else's attempt
            var forbidden = await Assert.ThrowsAsync<AppException>(() =>
                service.SubmitAsync(11, started.AttemptId, "another-key-123", request, CancellationToken.None));
            Assert.Equal(403, forbidden.StatusCode);

            await db.Database.ExecuteSqlRawAsync(
                "UPDATE exams SET answer_visibility = 'NONE' WHERE id = 1");
            var hiddenAttempt = await service.StartAsync(11,
                new StartStudentAttemptDto { ExamId = 1 }, CancellationToken.None);
            var hiddenResult = await service.SubmitAsync(11, hiddenAttempt.AttemptId,
                "hidden-answer-key", request, CancellationToken.None);

            Assert.Null(hiddenResult.ScorePercentage);
            Assert.Null(hiddenResult.CorrectCount);
            Assert.All(hiddenResult.Questions, q =>
            {
                Assert.Null(q.IsCorrect);
                Assert.Null(q.CorrectOptionIds);
                Assert.Null(q.Explanation);
            });
        }
    }

    [Fact]
    public async Task SavesDraftInDatabaseAndReplacesItOnSubmission()
    {
        var (connection, db) = await CreateDbAsync();
        await using (connection)
        await using (db)
        {
            var service = new StudentExamActionService(
                new StudentExamActionRepository(db), new UnusedPdfService());
            var started = await service.StartAsync(10,
                new StartStudentAttemptDto { ExamId = 1 }, CancellationToken.None);
            var draft = new SubmitStudentAttemptDto
            {
                Answers = [new StudentAnswerInputDto
                {
                    QuestionId = 101, SelectedOptionIds = [202]
                }]
            };

            await service.SaveDraftAsync(10, started.AttemptId, draft, CancellationToken.None);
            var loaded = await service.GetDraftAsync(10, started.AttemptId, CancellationToken.None);
            Assert.Equal([202L], loaded.Answers.Single(a => a.QuestionId == 101).SelectedOptionIds);
            Assert.Equal("IN_PROGRESS", (await db.ExamAttempts.SingleAsync()).Status);
            Assert.All(await db.AttemptAnswers.ToListAsync(), answer => Assert.Null(answer.IsCorrect));

            var forbidden = await Assert.ThrowsAsync<AppException>(() =>
                service.GetDraftAsync(11, started.AttemptId, CancellationToken.None));
            Assert.Equal(403, forbidden.StatusCode);

            var submitted = await service.SubmitAsync(10, started.AttemptId, "draft-submit-key",
                new SubmitStudentAttemptDto
                {
                    Answers = [new StudentAnswerInputDto
                    {
                        QuestionId = 101, SelectedOptionIds = [201]
                    }]
                }, CancellationToken.None);
            Assert.Equal(50, submitted.ScorePercentage);
            Assert.Equal([201L], await db.AttemptAnswerOptions
                .Where(o => o.AttemptAnswer.QuestionId == 101)
                .Select(o => o.SelectedOptionId).ToListAsync());
            Assert.Equal(2, await db.AttemptAnswers.CountAsync());

            var closed = await Assert.ThrowsAsync<AppException>(() =>
                service.SaveDraftAsync(10, started.AttemptId, draft, CancellationToken.None));
            Assert.Equal(409, closed.StatusCode);
        }
    }

    [Fact]
    public async Task ExportsPdfAndReturnsAnswerKeyAccordingToPolicy()
    {
        var (connection, db) = await CreateDbAsync();
        await using (connection)
        await using (db)
        {
            var service = new StudentExamActionService(
                new StudentExamActionRepository(db),
                new StudentPdfService());

            var pdfBytes = await service.ExportPdfAsync(
                10, 1, new ExportStudentExamPdfDto { PaperSize = "A5", ShuffleQuestions = true }, CancellationToken.None);
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdfBytes, 0, 4));
            Assert.Equal(1, await db.Exams.Where(e => e.Id == 1).Select(e => e.PdfDownloadCount).SingleAsync());

            var badPaper = await Assert.ThrowsAsync<AppException>(() =>
                service.ExportPdfAsync(10, 1, new ExportStudentExamPdfDto { PaperSize = "A3" }, CancellationToken.None));
            Assert.Equal(400, badPaper.StatusCode);

            var emptyExam = await Assert.ThrowsAsync<AppException>(() =>
                service.ExportPdfAsync(10, 3, new ExportStudentExamPdfDto { PaperSize = "A4" }, CancellationToken.None));
            Assert.Equal(422, emptyExam.StatusCode);

            var key = await service.GetAnswerKeyAsync(1, CancellationToken.None);
            Assert.Equal(2, key.Answers.Count);
            Assert.Equal(new long[] { 203, 205 }, key.Answers[1].CorrectOptionIds.OrderBy(x => x).ToArray());

            var forbiddenKey = await Assert.ThrowsAsync<AppException>(() =>
                service.GetAnswerKeyAsync(2, CancellationToken.None));
            Assert.Equal(403, forbiddenKey.StatusCode);
        }
    }

    [Fact]
    public async Task CheckOfflineGradesIdempotentlyValidatesIdsAndDoesNotIncrementOnlineCount()
    {
        var (connection, db) = await CreateDbAsync();
        await using (connection)
        await using (db)
        {
            var service = new StudentExamActionService(
                new StudentExamActionRepository(db),
                new UnusedPdfService());

            var request = new SubmitStudentAttemptDto
            {
                Answers =
                [
                    new StudentAnswerInputDto { QuestionId = 101, SelectedOptionIds = [201] },
                    new StudentAnswerInputDto { QuestionId = 102, SelectedOptionIds = [203] }
                ]
            };

            var first = await service.CheckOfflineAsync(
                10, 1, "offline-key-1234", request, CancellationToken.None);
            var replay = await service.CheckOfflineAsync(
                10, 1, "offline-key-1234", request, CancellationToken.None);

            Assert.Equal("OFFLINE_CHECK", first.AttemptMode);
            Assert.Equal(1, first.CorrectCount);
            Assert.Equal(50m, first.ScorePercentage);
            Assert.Equal(first.AttemptId, replay.AttemptId);
            Assert.Equal(1, await db.ExamAttempts.CountAsync());
            Assert.Equal(0, await db.Exams.Where(e => e.Id == 1).Select(e => e.OnlineAttemptCount).SingleAsync());

            var conflict = await Assert.ThrowsAsync<AppException>(() =>
                service.CheckOfflineAsync(10, 1, "offline-key-1234", new SubmitStudentAttemptDto
                {
                    Answers = [new StudentAnswerInputDto { QuestionId = 101, SelectedOptionIds = [202] }]
                }, CancellationToken.None));
            Assert.Equal(409, conflict.StatusCode);

            // Wrong question / option IDs must fail with 422 and leave DB untouched
            var wrongQuestion = await Assert.ThrowsAsync<AppException>(() =>
                service.CheckOfflineAsync(10, 1, "offline-key-wrong-q", new SubmitStudentAttemptDto
                {
                    Answers = [new StudentAnswerInputDto { QuestionId = 103, SelectedOptionIds = [206] }]
                }, CancellationToken.None));
            Assert.Equal(422, wrongQuestion.StatusCode);

            var wrongOption = await Assert.ThrowsAsync<AppException>(() =>
                service.CheckOfflineAsync(10, 1, "offline-key-wrong-o", new SubmitStudentAttemptDto
                {
                    Answers = [new StudentAnswerInputDto { QuestionId = 101, SelectedOptionIds = [203] }]
                }, CancellationToken.None));
            Assert.Equal(422, wrongOption.StatusCode);

            var forbiddenExam = await Assert.ThrowsAsync<AppException>(() =>
                service.CheckOfflineAsync(10, 2, "offline-key-forbidden", new SubmitStudentAttemptDto
                {
                    Answers = [new StudentAnswerInputDto { QuestionId = 103, SelectedOptionIds = [206] }]
                }, CancellationToken.None));
            Assert.Equal(403, forbiddenExam.StatusCode);

            var badKey = await Assert.ThrowsAsync<AppException>(() =>
                service.CheckOfflineAsync(10, 1, "short", request, CancellationToken.None));
            Assert.Equal(400, badKey.StatusCode);

            var duplicateQuestion = await Assert.ThrowsAsync<AppException>(() =>
                service.CheckOfflineAsync(10, 1, "offline-key-dup-q", new SubmitStudentAttemptDto
                {
                    Answers =
                    [
                        new StudentAnswerInputDto { QuestionId = 101, SelectedOptionIds = [201] },
                        new StudentAnswerInputDto { QuestionId = 101, SelectedOptionIds = [202] }
                    ]
                }, CancellationToken.None));
            Assert.Equal(400, duplicateQuestion.StatusCode);

            Assert.Equal(1, await db.ExamAttempts.CountAsync());
        }
    }

    [Fact]
    public async Task ConcurrentSubmitRaceReplaysMatchingKeyAndRejectsDifferentKey()
    {
        var (connection, db) = await CreateDbAsync();
        await using (connection)
        await using (db)
        {
            var realRepo = new StudentExamActionRepository(db);
            var realService = new StudentExamActionService(realRepo, new UnusedPdfService());

            var started = await realService.StartAsync(10,
                new StartStudentAttemptDto { ExamId = 1 }, CancellationToken.None);
            var request = new SubmitStudentAttemptDto
            {
                Answers =
                [
                    new StudentAnswerInputDto { QuestionId = 101, SelectedOptionIds = [201] },
                    new StudentAnswerInputDto { QuestionId = 102, SelectedOptionIds = [203, 205] }
                ]
            };

            // Simulate another request committing right before TryMarkAttemptSubmittedAsync executes
            var racingRepo = new SimulateWinnerBeforeMarkRepository(realRepo, async (attemptId, ct) =>
            {
                await db.ExamAttempts
                    .Where(a => a.Id == attemptId && a.Status == "IN_PROGRESS")
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(a => a.Status, "SUBMITTED")
                        .SetProperty(a => a.SubmittedAt, DateTime.UtcNow)
                        .SetProperty(a => a.CorrectCount, 2)
                        .SetProperty(a => a.ScorePercentage, 100m)
                        .SetProperty(a => a.QuestionOrderSnapshot,
                            "{\"Order\":[101,102],\"Versions\":{},\"KeyHash\":\"4A8D3714C0174CC86ECAC4038710018E7A65258ADCC87B0E5883D32702B9DBBF\",\"PayloadHash\":\"DIFFERENT\"}"),
                        ct);
            });
            var racingService = new StudentExamActionService(racingRepo, new UnusedPdfService());

            var raceConflict = await Assert.ThrowsAsync<AppException>(() =>
                racingService.SubmitAsync(10, started.AttemptId, "loser-key-1234", request, CancellationToken.None));
            Assert.Equal(409, raceConflict.StatusCode);
        }
    }

    [Fact]
    public async Task SubmitRollsBackWhenMidTransactionWriteFailsAndRejectsChangedExam()
    {
        var (connection, db) = await CreateDbAsync();
        await using (connection)
        await using (db)
        {
            var realRepo = new StudentExamActionRepository(db);
            var failingRepo = new FailOnSaveAnswersRepository(realRepo);
            var failingService = new StudentExamActionService(failingRepo, new UnusedPdfService());

            var started = await failingService.StartAsync(10,
                new StartStudentAttemptDto { ExamId = 1 }, CancellationToken.None);

            var validRequest = new SubmitStudentAttemptDto
            {
                Answers =
                [
                    new StudentAnswerInputDto { QuestionId = 101, SelectedOptionIds = [201] },
                    new StudentAnswerInputDto { QuestionId = 102, SelectedOptionIds = [203, 205] }
                ]
            };

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                failingService.SubmitAsync(10, started.AttemptId, "rollback-key-1234", validRequest, CancellationToken.None));

            // Transaction must roll back both Attempt status and OnlineAttemptCount
            var storedAttempt = await db.ExamAttempts.AsNoTracking().SingleAsync(a => a.Id == started.AttemptId);
            Assert.Equal("IN_PROGRESS", storedAttempt.Status);
            Assert.Equal(0, await db.AttemptAnswers.CountAsync());
            Assert.Equal(0, await db.Exams.Where(e => e.Id == 1).Select(e => e.OnlineAttemptCount).SingleAsync());

            // Modifying exam question after StartAsync must return 409 on submit
            await db.Database.ExecuteSqlRawAsync(
                "UPDATE exam_questions SET content = '2 + 3?' WHERE id = 101");
            var realService = new StudentExamActionService(realRepo, new UnusedPdfService());
            var changedEx = await Assert.ThrowsAsync<AppException>(() =>
                realService.SubmitAsync(10, started.AttemptId, "after-change-key", validRequest, CancellationToken.None));
            Assert.Equal(409, changedEx.StatusCode);
        }
    }

    private sealed class UnusedPdfService : IStudentPdfService
    {
        public byte[] Generate(string title, string paperSize, IReadOnlyList<StudentQuestionDto> questions) =>
            throw new NotSupportedException();
        public byte[] GenerateResult(StudentAttemptDetailDto attempt, IReadOnlyList<StudentQuestionDto> questions,
            StudentAnswerKeyDto? answerKey) => throw new NotSupportedException();
    }

    private sealed class FailOnSaveAnswersRepository(IStudentExamActionRepository inner) : IStudentExamActionRepository
    {
        public Task<T> ExecuteInTransactionAsync<T>(
            IsolationLevel isolationLevel, Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default) =>
            inner.ExecuteInTransactionAsync(isolationLevel, action, cancellationToken);

        public Task<Exam?> GetPublicExamReadOnlyAsync(long examId, CancellationToken cancellationToken = default) =>
            inner.GetPublicExamReadOnlyAsync(examId, cancellationToken);

        public Task<List<ExamQuestion>> GetExamQuestionsWithOptionsReadOnlyAsync(long examId, CancellationToken cancellationToken = default) =>
            inner.GetExamQuestionsWithOptionsReadOnlyAsync(examId, cancellationToken);

        public Task AddAttemptAsync(ExamAttempt attempt, CancellationToken cancellationToken = default) =>
            inner.AddAttemptAsync(attempt, cancellationToken);

        public Task<ExamAttempt?> GetAttemptReadOnlyAsync(long attemptId, CancellationToken cancellationToken = default) =>
            inner.GetAttemptReadOnlyAsync(attemptId, cancellationToken);

        public Task<bool> TryMarkAttemptSubmittedAsync(
            long attemptId, long studentId, DateTime submittedAt, int? correctCount, decimal? scorePercentage,
            string snapshotJson, CancellationToken cancellationToken = default) =>
            inner.TryMarkAttemptSubmittedAsync(attemptId, studentId, submittedAt, correctCount, scorePercentage, snapshotJson, cancellationToken);

        public Task ReplaceAttemptAnswersAsync(long attemptId, IEnumerable<AttemptAnswer> answers,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Simulated write failure mid-transaction.");

        public Task IncrementOnlineAttemptCountAsync(long examId, CancellationToken cancellationToken = default) =>
            inner.IncrementOnlineAttemptCountAsync(examId, cancellationToken);

        public Task IncrementPdfDownloadCountAsync(long examId, CancellationToken cancellationToken = default) =>
            inner.IncrementPdfDownloadCountAsync(examId, cancellationToken);

        public Task AcquireOfflineLockAsync(long studentId, long examId, string keyHash, CancellationToken cancellationToken = default) =>
            inner.AcquireOfflineLockAsync(studentId, examId, keyHash, cancellationToken);

        public Task<ExamAttempt?> FindOfflineAttemptByKeyAsync(long studentId, long examId, string keyHash, CancellationToken cancellationToken = default) =>
            inner.FindOfflineAttemptByKeyAsync(studentId, examId, keyHash, cancellationToken);

        public Task<List<AttemptAnswer>> GetAttemptAnswersWithOptionsReadOnlyAsync(long attemptId, CancellationToken cancellationToken = default) =>
            inner.GetAttemptAnswersWithOptionsReadOnlyAsync(attemptId, cancellationToken);
    }

    private sealed class SimulateWinnerBeforeMarkRepository(
        IStudentExamActionRepository inner,
        Func<long, CancellationToken, Task> onBeforeMark) : IStudentExamActionRepository
    {
        public Task<T> ExecuteInTransactionAsync<T>(
            IsolationLevel isolationLevel, Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default) =>
            inner.ExecuteInTransactionAsync(isolationLevel, action, cancellationToken);

        public Task<Exam?> GetPublicExamReadOnlyAsync(long examId, CancellationToken cancellationToken = default) =>
            inner.GetPublicExamReadOnlyAsync(examId, cancellationToken);

        public Task<List<ExamQuestion>> GetExamQuestionsWithOptionsReadOnlyAsync(long examId, CancellationToken cancellationToken = default) =>
            inner.GetExamQuestionsWithOptionsReadOnlyAsync(examId, cancellationToken);

        public Task AddAttemptAsync(ExamAttempt attempt, CancellationToken cancellationToken = default) =>
            inner.AddAttemptAsync(attempt, cancellationToken);

        public Task<ExamAttempt?> GetAttemptReadOnlyAsync(long attemptId, CancellationToken cancellationToken = default) =>
            inner.GetAttemptReadOnlyAsync(attemptId, cancellationToken);

        public async Task<bool> TryMarkAttemptSubmittedAsync(
            long attemptId, long studentId, DateTime submittedAt, int? correctCount, decimal? scorePercentage,
            string snapshotJson, CancellationToken cancellationToken = default)
        {
            await onBeforeMark(attemptId, cancellationToken);
            return await inner.TryMarkAttemptSubmittedAsync(
                attemptId, studentId, submittedAt, correctCount, scorePercentage, snapshotJson, cancellationToken);
        }

        public Task ReplaceAttemptAnswersAsync(long attemptId, IEnumerable<AttemptAnswer> answers,
            CancellationToken cancellationToken = default) =>
            inner.ReplaceAttemptAnswersAsync(attemptId, answers, cancellationToken);

        public Task IncrementOnlineAttemptCountAsync(long examId, CancellationToken cancellationToken = default) =>
            inner.IncrementOnlineAttemptCountAsync(examId, cancellationToken);

        public Task IncrementPdfDownloadCountAsync(long examId, CancellationToken cancellationToken = default) =>
            inner.IncrementPdfDownloadCountAsync(examId, cancellationToken);

        public Task AcquireOfflineLockAsync(long studentId, long examId, string keyHash, CancellationToken cancellationToken = default) =>
            inner.AcquireOfflineLockAsync(studentId, examId, keyHash, cancellationToken);

        public Task<ExamAttempt?> FindOfflineAttemptByKeyAsync(long studentId, long examId, string keyHash, CancellationToken cancellationToken = default) =>
            inner.FindOfflineAttemptByKeyAsync(studentId, examId, keyHash, cancellationToken);

        public Task<List<AttemptAnswer>> GetAttemptAnswersWithOptionsReadOnlyAsync(long attemptId, CancellationToken cancellationToken = default) =>
            inner.GetAttemptAnswersWithOptionsReadOnlyAsync(attemptId, cancellationToken);
    }
}
