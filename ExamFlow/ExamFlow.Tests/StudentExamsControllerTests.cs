using System.Security.Claims;
using ExamFlow.API.Controllers;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace ExamFlow.Tests;

public class StudentExamsControllerTests
{
    [Fact]
    public async Task SearchPublicExams_Returns401_WhenUnauthenticatedInProduction()
    {
        var controller = CreateController(environmentName: Environments.Production, allowDevFallback: false);

        var actionResult = await controller.SearchPublicExams(new PublicExamFilterRequest(), headerStudentId: 3, CancellationToken.None);

        Assert.IsType<UnauthorizedObjectResult>(actionResult.Result);
    }

    [Fact]
    public async Task SearchPublicExams_Returns403_WhenAuthenticatedAsNonStudent()
    {
        var controller = CreateController(
            environmentName: Environments.Development,
            allowDevFallback: true,
            user: CreateUser(userId: 9, role: "LECTURER"));

        var actionResult = await controller.SearchPublicExams(new PublicExamFilterRequest(), headerStudentId: 3, CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, objectResult.StatusCode);
    }

    [Fact]
    public async Task SearchPublicExams_UsesJwtClaimAndIgnoresHeader_WhenAuthenticatedAsStudent()
    {
        var stubService = new StubStudentExamService();
        var controller = CreateController(
            environmentName: Environments.Production,
            allowDevFallback: false,
            user: CreateUser(userId: 77, role: "STUDENT"),
            service: stubService);

        var actionResult = await controller.SearchPublicExams(new PublicExamFilterRequest(), headerStudentId: 3, CancellationToken.None);

        Assert.IsType<OkObjectResult>(actionResult.Result);
        Assert.Equal(77, stubService.LastStudentId);
    }

    [Fact]
    public async Task SearchPublicExams_AllowsHeaderFallback_OnlyInDevelopmentWhenEnabled()
    {
        var stubService = new StubStudentExamService();
        var controller = CreateController(
            environmentName: Environments.Development,
            allowDevFallback: true,
            service: stubService);

        var actionResult = await controller.SearchPublicExams(new PublicExamFilterRequest(), headerStudentId: 3, CancellationToken.None);

        Assert.IsType<OkObjectResult>(actionResult.Result);
        Assert.Equal(3, stubService.LastStudentId);
    }

    private static ClaimsPrincipal CreateUser(long userId, string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestJwt"));
    }

    private static StudentExamsController CreateController(
        string environmentName,
        bool allowDevFallback,
        ClaimsPrincipal? user = null,
        StubStudentExamService? service = null)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DemoAuth:AllowStudentHeaderFallback"] = allowDevFallback.ToString()
            })
            .Build();

        var controller = new StudentExamsController(
            service ?? new StubStudentExamService(),
            new FakeHostEnvironment(environmentName),
            config)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = user ?? new ClaimsPrincipal(new ClaimsIdentity())
                }
            }
        };

        return controller;
    }

    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public FakeHostEnvironment(string environmentName) => EnvironmentName = environmentName;
        public string EnvironmentName { get; set; }
        public string ApplicationName { get; set; } = "ExamFlow.API";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class StubStudentExamService : IStudentExamService
    {
        public long LastStudentId { get; private set; }

        public Task<List<GradeLevelDto>> GetActiveGradeLevelsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<GradeLevelDto>());

        public Task<List<StudentFolderDto>> GetPublicFoldersAsync(long? subjectId, long? gradeLevelId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<StudentFolderDto>());

        public Task<PagedResultDto<PublicExamSummaryDto>> SearchPublicExamsAsync(long studentId, PublicExamFilterRequest filter, CancellationToken cancellationToken = default)
        {
            LastStudentId = studentId;
            return Task.FromResult(new PagedResultDto<PublicExamSummaryDto>());
        }

        public Task<PublicExamDetailDto?> GetPublicExamDetailAsync(long studentId, long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult<PublicExamDetailDto?>(null);

        public Task<List<PublicExamSummaryDto>> GetBookmarkedExamsAsync(long studentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<PublicExamSummaryDto>());

        public Task<int> GetBookmarkedExamCountAsync(long studentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(0);

        public Task<bool> AddBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<bool> RemoveBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<ErrorReportSubmissionResult> SubmitErrorReportAsync(long studentId, CreateErrorReportRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ErrorReportSubmissionResult { Success = true, StatusCode = 200 });
    }
}
