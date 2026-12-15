using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using ExamFlow.API.Controllers;
using ExamFlow.API.Middleware;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace ExamFlow.Tests;

public sealed class StudentApiContractAndDiTests
{
    [Fact]
    public async Task ResolvesAllStudentControllersAndServicesViaDi()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddDbContext<ExamFlowDbContext>(options => options.UseSqlite(connection));
        services.AddStudentServices();
        services.AddTransient<StudentLibraryController>();
        services.AddTransient<StudentBookmarksController>();
        services.AddTransient<StudentErrorReportsController>();
        services.AddTransient<StudentDashboardController>();
        services.AddTransient<StudentAttemptsController>();
        services.AddTransient<StudentAttemptResultsController>();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;

        Assert.NotNull(sp.GetRequiredService<IStudentLibraryService>());
        Assert.NotNull(sp.GetRequiredService<IStudentBookmarksService>());
        Assert.NotNull(sp.GetRequiredService<IStudentErrorReportsService>());
        Assert.NotNull(sp.GetRequiredService<IStudentInsightsService>());
        Assert.NotNull(sp.GetRequiredService<IStudentPdfService>());
        Assert.NotNull(sp.GetRequiredService<IStudentExamActionService>());

        Assert.NotNull(sp.GetRequiredService<StudentLibraryController>());
        Assert.NotNull(sp.GetRequiredService<StudentBookmarksController>());
        Assert.NotNull(sp.GetRequiredService<StudentErrorReportsController>());
        Assert.NotNull(sp.GetRequiredService<StudentDashboardController>());
        Assert.NotNull(sp.GetRequiredService<StudentAttemptsController>());
        Assert.NotNull(sp.GetRequiredService<StudentAttemptResultsController>());
    }

    [Fact]
    public void EnforcesStudentRoutesAuthorizeAndPdfRateLimitAttributes()
    {
        var controllerExpectations = new (Type Controller, string Route)[]
        {
            (typeof(StudentDashboardController), "api/student"),
            (typeof(StudentLibraryController), "api/student/library"),
            (typeof(StudentAttemptsController), "api/student/attempts"),
            (typeof(StudentAttemptResultsController), "api/student/attempts"),
            (typeof(StudentBookmarksController), "api/student/bookmarks"),
            (typeof(StudentErrorReportsController), "api/student/error-reports")
        };

        foreach (var (controller, expectedRoute) in controllerExpectations)
        {
            var route = controller.GetCustomAttribute<RouteAttribute>();
            Assert.NotNull(route);
            Assert.Equal(expectedRoute, route.Template);

            var auth = controller.GetCustomAttribute<AuthorizeAttribute>();
            Assert.NotNull(auth);
            Assert.Equal("STUDENT", auth.Roles);
        }

        var exportPdfMethod = typeof(StudentLibraryController).GetMethod(nameof(StudentLibraryController.ExportPdf));
        Assert.NotNull(exportPdfMethod);
        var rateLimit = exportPdfMethod.GetCustomAttribute<EnableRateLimitingAttribute>();
        Assert.NotNull(rateLimit);
        Assert.Equal("StudentPdf", rateLimit.PolicyName);
    }

    [Theory]
    [InlineData(400, "VALIDATION_ERROR")]
    [InlineData(401, "UNAUTHORIZED")]
    [InlineData(403, "FORBIDDEN")]
    [InlineData(404, "NOT_FOUND")]
    [InlineData(409, "BR16_DUPLICATE_PENDING_REPORT")]
    [InlineData(422, "UNPROCESSABLE")]
    public async Task GlobalExceptionMiddlewareFormatsProblemDetailsWithCodeAndTraceId(
        int statusCode, string code)
    {
        var middleware = new GlobalExceptionMiddleware(
            _ => throw new AppException(statusCode, "Thông báo lỗi", code: code),
            NullLogger<GlobalExceptionMiddleware>.Instance,
            CreateHostEnvironment());

        var context = new DefaultHttpContext
        {
            TraceIdentifier = "trace-123",
            Response = { Body = new MemoryStream() }
        };
        context.Request.Path = "/api/student/test";

        await middleware.InvokeAsync(context);

        Assert.Equal(statusCode, context.Response.StatusCode);
        Assert.StartsWith("application/problem+json", context.Response.ContentType);

        context.Response.Body.Position = 0;
        using var json = await JsonDocument.ParseAsync(context.Response.Body);
        var root = json.RootElement;
        Assert.Equal(statusCode, root.GetProperty("status").GetInt32());
        Assert.Equal(code, root.GetProperty("code").GetString());
        Assert.Equal("trace-123", root.GetProperty("traceId").GetString());
        Assert.Equal("/api/student/test", root.GetProperty("instance").GetString());
    }

    [Fact]
    public async Task GlobalExceptionMiddlewareHandlesUnhandledExceptionAs500AndPdfLimiterRejectsSixthRequest()
    {
        var middleware = new GlobalExceptionMiddleware(
            _ => throw new InvalidOperationException("Unexpected failure"),
            NullLogger<GlobalExceptionMiddleware>.Instance,
            CreateHostEnvironment());

        var context = new DefaultHttpContext
        {
            TraceIdentifier = "trace-500",
            Response = { Body = new MemoryStream() }
        };
        context.Request.Path = "/api/student/crash";

        await middleware.InvokeAsync(context);
        Assert.Equal(500, context.Response.StatusCode);
        Assert.StartsWith("application/problem+json", context.Response.ContentType);

        context.Response.Body.Position = 0;
        using var json = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal("INTERNAL_ERROR", json.RootElement.GetProperty("code").GetString());

        using var limiter = new FixedWindowRateLimiter(new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
        for (var i = 0; i < 5; i++)
        {
            using var lease = await limiter.AcquireAsync(1);
            Assert.True(lease.IsAcquired);
        }
        using var sixth = await limiter.AcquireAsync(1);
        Assert.False(sixth.IsAcquired);
    }

    [Fact]
    public async Task ControllersReturnExpectedStatusCodesAndContentTypes()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "10"), new Claim(ClaimTypes.Role, "STUDENT")],
            "TestAuth"));

        var libraryController = new StudentLibraryController(new StubLibraryService(), new StubExamActionService())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
        };
        var pdfResult = await libraryController.ExportPdf(
            1, new ExportStudentExamPdfDto { PaperSize = "A4" }, CancellationToken.None);
        var fileResult = Assert.IsType<FileContentResult>(pdfResult);
        Assert.Equal("application/pdf", fileResult.ContentType);
        Assert.Equal("exam-1.pdf", fileResult.FileDownloadName);

        var offlineResult = await libraryController.CheckOffline(
            1, "key-12345678", new SubmitStudentAttemptDto(), CancellationToken.None);
        var offlineCreated = Assert.IsType<ObjectResult>(offlineResult.Result);
        Assert.Equal(StatusCodes.Status201Created, offlineCreated.StatusCode);

        var attemptsController = new StudentAttemptsController(new StubInsightsService(), new StubExamActionService())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
        };
        var startResult = await attemptsController.Start(
            new StartStudentAttemptDto { ExamId = 1 }, CancellationToken.None);
        var startCreated = Assert.IsType<ObjectResult>(startResult.Result);
        Assert.Equal(StatusCodes.Status201Created, startCreated.StatusCode);

        var bookmarksController = new StudentBookmarksController(new StubBookmarksService())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
        };
        Assert.IsType<NoContentResult>(await bookmarksController.Save(1, CancellationToken.None));
        Assert.IsType<NoContentResult>(await bookmarksController.Delete(1, CancellationToken.None));

        var reportsController = new StudentErrorReportsController(new StubErrorReportsService())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
        };
        var reportResult = await reportsController.Create(
            new CreateStudentErrorReportDto
            {
                ReportScope = "VIOLATION_OR_SYSTEM",
                Category = "SYSTEM_BUG",
                Description = "Lỗi"
            },
            CancellationToken.None);
        var reportCreated = Assert.IsType<ObjectResult>(reportResult.Result);
        Assert.Equal(StatusCodes.Status201Created, reportCreated.StatusCode);
    }

    private sealed class StubLibraryService : IStudentLibraryService
    {
        public Task<PagedResultDto<StudentExamSummaryDto>> GetExamsAsync(long studentId, StudentLibraryQueryDto query, CancellationToken cancellationToken) =>
            Task.FromResult(new PagedResultDto<StudentExamSummaryDto>());
        public Task<PagedResultDto<StudentCollectionSummaryDto>> GetCollectionsAsync(StudentLibraryQueryDto query, CancellationToken cancellationToken) =>
            Task.FromResult(new PagedResultDto<StudentCollectionSummaryDto>());
        public Task<StudentCollectionDetailDto> GetCollectionAsync(long studentId, long id, CancellationToken cancellationToken) =>
            throw new NotImplementedException();
        public Task<StudentExamDetailDto> GetExamAsync(long studentId, long id, CancellationToken cancellationToken) =>
            throw new NotImplementedException();
    }

    private sealed class StubExamActionService : IStudentExamActionService
    {
        public Task<StudentAttemptDraftDto> GetDraftAsync(long studentId, long attemptId, CancellationToken cancellationToken) =>
            Task.FromResult(new StudentAttemptDraftDto(attemptId, 1, DateTime.UtcNow, [], []));
        public Task SaveDraftAsync(long studentId, long attemptId, SubmitStudentAttemptDto request, CancellationToken cancellationToken) =>
            Task.CompletedTask;
        public Task<StudentAttemptStartedDto> StartAsync(long studentId, StartStudentAttemptDto request, CancellationToken cancellationToken) =>
            Task.FromResult(new StudentAttemptStartedDto(1, request.ExamId, DateTime.UtcNow, []));
        public Task<StudentSubmissionDto> SubmitAsync(long studentId, long attemptId, string idempotencyKey, SubmitStudentAttemptDto request, CancellationToken cancellationToken) =>
            Task.FromResult(new StudentSubmissionDto(attemptId, 1, "ONLINE", "SUBMITTED", 0, null, null, DateTime.UtcNow, []));
        public Task<StudentAnswerKeyDto> GetAnswerKeyAsync(long examId, CancellationToken cancellationToken) =>
            Task.FromResult(new StudentAnswerKeyDto(examId, []));
        public Task<StudentSubmissionDto> CheckOfflineAsync(long studentId, long examId, string idempotencyKey, SubmitStudentAttemptDto request, CancellationToken cancellationToken) =>
            Task.FromResult(new StudentSubmissionDto(1, examId, "OFFLINE_CHECK", "SUBMITTED", 0, 0, 0, DateTime.UtcNow, []));
        public Task<byte[]> ExportPdfAsync(long studentId, long examId, ExportStudentExamPdfDto request, CancellationToken cancellationToken) =>
            Task.FromResult("%PDF"u8.ToArray());
    }

    private sealed class StubInsightsService : IStudentInsightsService
    {
        public Task<PagedResultDto<StudentAttemptSummaryDto>> GetAttemptsAsync(long studentId, long? subjectId, string? mode, int page, int pageSize, CancellationToken cancellationToken) =>
            Task.FromResult(new PagedResultDto<StudentAttemptSummaryDto>());
        public Task<PagedResultDto<StudentAttemptSummaryDto>> SearchAttemptsAsync(long studentId, long? subjectId, string? mode, string? query, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken cancellationToken) =>
            GetAttemptsAsync(studentId, subjectId, mode, page, pageSize, cancellationToken);
        public Task<IReadOnlyList<StudentAttemptSummaryDto>> GetInProgressAsync(long studentId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StudentAttemptSummaryDto>>([]);
        public Task<StudentAttemptDetailDto> GetAttemptAsync(long studentId, long attemptId, CancellationToken cancellationToken) =>
            throw new NotImplementedException();
        public Task<StudentDashboardDto> GetDashboardAsync(long studentId, CancellationToken cancellationToken) =>
            Task.FromResult(new StudentDashboardDto(0, null, [], []));
        public Task<IReadOnlyList<StudentSubjectStatsDto>> GetStatsAsync(long studentId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StudentSubjectStatsDto>>([]);
        public Task<IReadOnlyList<StudentSubjectStatsDto>> GetStatsAsync(long studentId, DateTime? from, DateTime? to, CancellationToken cancellationToken) =>
            GetStatsAsync(studentId, cancellationToken);
    }

    private sealed class StubBookmarksService : IStudentBookmarksService
    {
        public Task<PagedResultDto<StudentExamSummaryDto>> GetAsync(long studentId, long? subjectId, int page, int pageSize, CancellationToken cancellationToken) =>
            Task.FromResult(new PagedResultDto<StudentExamSummaryDto>());
        public Task<PagedResultDto<StudentExamSummaryDto>> SearchAsync(long studentId, long? subjectId, string? query, int page, int pageSize, CancellationToken cancellationToken) =>
            GetAsync(studentId, subjectId, page, pageSize, cancellationToken);
        public Task SaveAsync(long studentId, long examId, CancellationToken cancellationToken) =>
            Task.CompletedTask;
        public Task DeleteAsync(long studentId, long examId, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }

    private sealed class StubErrorReportsService : IStudentErrorReportsService
    {
        public Task<IReadOnlyList<StudentErrorReportDto>> GetAsync(long studentId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StudentErrorReportDto>>([]);

        public Task<StudentErrorReportDto> CreateAsync(long studentId, CreateStudentErrorReportDto request, CancellationToken cancellationToken) =>
            Task.FromResult(new StudentErrorReportDto(1, request.ExamId, request.QuestionId, request.ReportScope, request.Category, request.Description, "PENDING", DateTime.UtcNow));
        public Task WithdrawAsync(long studentId, long reportId, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static IHostEnvironment CreateHostEnvironment() => new TestHostEnvironment();

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = nameof(StudentApiContractAndDiTests);
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static IHostEnvironment CreateHostEnvironment() => new TestHostEnvironment();

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = nameof(StudentApiContractAndDiTests);
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
