using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using ExamFlow.Infrastructure.Implement.Repositories;
using ExamFlow.Infrastructure.Implement.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Tests;

public sealed class StudentSqlServerIntegrationTests
{
    [Fact]
    public async Task OfflineCheckIsIdempotentAcrossConcurrentConnections()
    {
        var server = Environment.GetEnvironmentVariable("EXAMFLOW_TEST_SQLSERVER");
        if (string.IsNullOrWhiteSpace(server))
            return;

        var connectionString = new SqlConnectionStringBuilder(server)
        {
            InitialCatalog = $"ExamFlowStudentTest_{Guid.NewGuid():N}"
        }.ConnectionString;
        var options = new DbContextOptionsBuilder<ExamFlowDbContext>()
            .UseSqlServer(connectionString).Options;

        await using (var setup = new ExamFlowDbContext(options))
        {
            await setup.Database.EnsureCreatedAsync();
        }

        try
        {
            var ids = await SeedAsync(options);
            var request = new SubmitStudentAttemptDto
            {
                Answers = [new StudentAnswerInputDto
                {
                    QuestionId = ids.QuestionId,
                    SelectedOptionIds = [ids.OptionId]
                }]
            };

            async Task<StudentSubmissionDto> CheckAsync()
            {
                await using var context = new ExamFlowDbContext(options);
                var service = new StudentExamActionService(
                    new StudentExamActionRepository(context), new StudentPdfService());
                return await service.CheckOfflineAsync(ids.StudentId, ids.ExamId,
                    "offline-same-key", request, CancellationToken.None);
            }

            var results = await Task.WhenAll(CheckAsync(), CheckAsync());
            await using var verify = new ExamFlowDbContext(options);
            Assert.All(results, result => Assert.Equal(100, result.ScorePercentage));
            Assert.Equal(results[0].AttemptId, results[1].AttemptId);
            Assert.Equal(1, await verify.ExamAttempts.CountAsync());
            Assert.Equal(1, await verify.AttemptAnswers.CountAsync());
            Assert.Equal(0, await verify.Exams.Select(e => e.OnlineAttemptCount).SingleAsync());

            var service = new StudentExamActionService(
                new StudentExamActionRepository(verify), new StudentPdfService());
            var changedPayload = new SubmitStudentAttemptDto
            {
                Answers = [new StudentAnswerInputDto
                {
                    QuestionId = ids.QuestionId,
                    SelectedOptionIds = []
                }]
            };
            var reusedKey = await Assert.ThrowsAsync<AppException>(() =>
                service.CheckOfflineAsync(ids.StudentId, ids.ExamId,
                    "offline-same-key", changedPayload, CancellationToken.None));
            Assert.Equal(409, reusedKey.StatusCode);

            var invalidAnswer = new SubmitStudentAttemptDto
            {
                Answers = [new StudentAnswerInputDto
                {
                    QuestionId = ids.QuestionId,
                    SelectedOptionIds = [999999]
                }]
            };
            var invalid = await Assert.ThrowsAsync<AppException>(() =>
                service.CheckOfflineAsync(ids.StudentId, ids.ExamId,
                    "offline-invalid-key", invalidAnswer, CancellationToken.None));
            Assert.Equal(422, invalid.StatusCode);
            Assert.Equal(1, await verify.ExamAttempts.CountAsync());

            async Task<int> ReportAsync()
            {
                await using var context = new ExamFlowDbContext(options);
                var reports = new StudentErrorReportsService(new StudentErrorReportsRepository(context));
                try
                {
                    await reports.CreateAsync(ids.StudentId,
                        new CreateStudentErrorReportDto
                        {
                            ReportScope = "EXAM_CONTENT",
                            Category = "WRONG_ANSWER",
                            Description = "Cần kiểm tra câu hỏi",
                            ExamId = ids.ExamId,
                            QuestionId = ids.QuestionId
                        }, CancellationToken.None);
                    return 201;
                }
                catch (AppException error)
                {
                    Assert.Equal("BR16_DUPLICATE_PENDING_REPORT", error.Code);
                    return error.StatusCode;
                }
            }

            var reportStatuses = await Task.WhenAll(ReportAsync(), ReportAsync());
            Assert.Equal(new[] { 201, 409 }, reportStatuses.OrderBy(status => status));
            Assert.Equal(1, await verify.ExamErrorReports.CountAsync());
            var reportService = new StudentErrorReportsService(new StudentErrorReportsRepository(verify));
            Assert.Single(await reportService.GetAsync(ids.StudentId, CancellationToken.None));
            Assert.Empty(await reportService.GetAsync(ids.StudentId + 1, CancellationToken.None));

            var started = await service.StartAsync(ids.StudentId,
                new StartStudentAttemptDto { ExamId = ids.ExamId }, CancellationToken.None);
            await service.SaveDraftAsync(ids.StudentId, started.AttemptId, request, CancellationToken.None);
            var savedDraft = await service.GetDraftAsync(
                ids.StudentId, started.AttemptId, CancellationToken.None);
            Assert.Equal(ids.OptionId, savedDraft.Answers.Single().SelectedOptionIds.Single());
            async Task<StudentSubmissionDto> SubmitAsync()
            {
                await using var context = new ExamFlowDbContext(options);
                var action = new StudentExamActionService(
                    new StudentExamActionRepository(context), new StudentPdfService());
                return await action.SubmitAsync(ids.StudentId, started.AttemptId,
                    "online-same-key", request, CancellationToken.None);
            }

            var onlineResults = await Task.WhenAll(SubmitAsync(), SubmitAsync());
            Assert.All(onlineResults, result => Assert.Equal(100, result.ScorePercentage));
            Assert.Equal(1, await verify.ExamAttempts.CountAsync(a => a.AttemptMode == "ONLINE"));
            Assert.Equal(1, await verify.Exams.Select(e => e.OnlineAttemptCount).SingleAsync());
        }
        finally
        {
            await using var cleanup = new ExamFlowDbContext(options);
            await cleanup.Database.EnsureDeletedAsync();
        }
    }

    private static async Task<(long StudentId, long ExamId, long QuestionId, long OptionId)> SeedAsync(
        DbContextOptions<ExamFlowDbContext> options)
    {
        await using var db = new ExamFlowDbContext(options);
        var lecturer = new User
        {
            Email = "lecturer@student-test.invalid",
            FullName = "Giảng viên thử nghiệm",
            Role = "LECTURER",
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        var student = new User
        {
            Email = "student@student-test.invalid",
            FullName = "Sinh viên thử nghiệm",
            Role = "STUDENT",
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Users.AddRange(lecturer, student);
        await db.SaveChangesAsync();

        var subject = new Subject
        {
            Name = "Toán",
            CreatedBy = lecturer.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Subjects.Add(subject);
        await db.SaveChangesAsync();

        var folder = new Folder
        {
            OwnerId = lecturer.Id,
            Level = 0,
            SubjectId = subject.Id,
            Name = "Đề Toán",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Folders.Add(folder);
        await db.SaveChangesAsync();

        var exam = new Exam
        {
            OwnerId = lecturer.Id,
            FolderId = folder.Id,
            Title = "Đề thử nghiệm",
            MaterialType = "EXAM",
            SourceFileType = "TEXT",
            DefaultPaperSize = "A4",
            Visibility = "PUBLIC",
            AnswerVisibility = "WITH_ANSWERS",
            HasAnswerKey = true,
            QuestionCount = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Exams.Add(exam);
        await db.SaveChangesAsync();

        var question = new ExamQuestion
        {
            ExamId = exam.Id,
            QuestionOrder = 1,
            QuestionType = "SINGLE_CHOICE",
            Content = "2 + 2?",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            QuestionOptions = [new QuestionOption
            {
                OptionOrder = 1,
                OptionLabel = "A",
                Content = "4",
                IsCorrect = true
            }]
        };
        db.ExamQuestions.Add(question);
        await db.SaveChangesAsync();

        // The isolated database has no migration for the public library view.
        await db.Database.ExecuteSqlRawAsync("""
            CREATE VIEW dbo.v_public_library_exams AS
            SELECT e.id AS exam_id, e.title, e.material_type,
                   e.default_paper_size, e.answer_visibility,
                   e.has_answer_key, e.question_count, e.share_slug,
                   e.pdf_download_count, e.online_attempt_count,
                   e.created_at, e.updated_at, e.owner_id AS lecturer_id,
                   u.full_name AS lecturer_name, s.id AS subject_id,
                   s.name AS subject_name, CAST(NULL AS bigint) AS grade_level_id,
                   CAST(NULL AS nvarchar(100)) AS grade_level_name
            FROM dbo.exams AS e
            JOIN dbo.users AS u ON u.id = e.owner_id
            JOIN dbo.folders AS f ON f.id = e.folder_id
            JOIN dbo.subjects AS s ON s.id = f.subject_id
            WHERE e.visibility = 'PUBLIC' AND e.is_moderated_hidden = 0
              AND e.deleted_at IS NULL;
            """);
        return (student.Id, exam.Id, question.Id, question.QuestionOptions.Single().Id);
    }
}
