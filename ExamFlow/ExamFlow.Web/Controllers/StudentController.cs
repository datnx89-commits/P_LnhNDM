using System.Security.Claims;
using System.Text.Json;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Web.Models;
using ExamFlow.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.Web.Controllers;

[Route("student")]
public class StudentController : Controller
{
    private const long FallbackDemoStudentId = 3;
    private const string LibraryFilterSessionKey = "Student.LibraryFilter";
    private const string BookmarksFilterSessionKey = "Student.BookmarksFilter";

    private readonly StudentApiClient _apiClient;
    private readonly IConfiguration _configuration;

    public StudentController(StudentApiClient apiClient, IConfiguration configuration)
    {
        _apiClient = apiClient;
        _configuration = configuration;
    }

    /// <summary>S-02: Public Exam Library &amp; Filter (UC34) — clean URL backed by Session filter state.</summary>
    [HttpGet("library")]
    public async Task<IActionResult> Library(CancellationToken cancellationToken)
    {
        // Keep browser URL clean: strip any manually typed query parameters.
        if (Request.Query.Count > 0)
        {
            return RedirectToAction(nameof(Library));
        }

        var studentId = ResolveStudentId();
        var filter = LoadFromSession<PublicExamFilterRequest>(LibraryFilterSessionKey) ?? new PublicExamFilterRequest();
        filter.Page = Math.Max(1, filter.Page);
        filter.PageSize = Math.Clamp(filter.PageSize, 1, 100);

        var model = new StudentLibraryViewModel { Filter = filter };

        try
        {
            var subjectsTask = _apiClient.GetSubjectsAsync(cancellationToken);
            var gradesTask = _apiClient.GetGradeLevelsAsync(studentId, cancellationToken);
            var foldersTask = _apiClient.GetPublicFoldersAsync(filter.SubjectId, filter.GradeLevelId, studentId, cancellationToken);
            var examsTask = _apiClient.SearchPublicExamsAsync(studentId, filter, cancellationToken);
            var bookmarkCountTask = _apiClient.GetBookmarkCountAsync(studentId, cancellationToken);

            await Task.WhenAll(subjectsTask, gradesTask, foldersTask, examsTask, bookmarkCountTask);

            model.Subjects = (await subjectsTask).Where(s => !s.IsHidden).ToList();
            model.GradeLevels = await gradesTask;
            model.Folders = await foldersTask;
            model.Exams = await examsTask;
            model.TotalBookmarkedCount = await bookmarkCountTask;
            ViewData["BookmarkCount"] = model.TotalBookmarkedCount;
        }
        catch (HttpRequestException)
        {
            model.ApiError = "Cannot connect to ExamFlow.API. Please ensure ExamFlow.API is running.";
        }

        ViewData["ActiveNav"] = "library";
        ViewData["Breadcrumb"] = "Public Exam Library";
        return View(model);
    }

    /// <summary>UC34: Apply library filters via POST-Redirect-GET so no query parameters appear in the URL.</summary>
    [HttpPost("library")]
    [ValidateAntiForgeryToken]
    public IActionResult ApplyLibraryFilter(PublicExamFilterRequest filter)
    {
        filter.Page = 1;
        filter.PageSize = Math.Clamp(filter.PageSize <= 0 ? 20 : filter.PageSize, 1, 100);
        SaveToSession(LibraryFilterSessionKey, filter);
        return RedirectToAction(nameof(Library));
    }

    /// <summary>UC34: Change library page via POST-Redirect-GET to keep URL clean.</summary>
    [HttpPost("library/page")]
    [ValidateAntiForgeryToken]
    public IActionResult ChangeLibraryPage(int page)
    {
        var filter = LoadFromSession<PublicExamFilterRequest>(LibraryFilterSessionKey) ?? new PublicExamFilterRequest();
        filter.Page = Math.Max(1, page);
        SaveToSession(LibraryFilterSessionKey, filter);
        return RedirectToAction(nameof(Library));
    }

    /// <summary>UC34: Reset library filters.</summary>
    [HttpPost("library/reset")]
    [ValidateAntiForgeryToken]
    public IActionResult ResetLibraryFilter()
    {
        HttpContext.Session.Remove(LibraryFilterSessionKey);
        return RedirectToAction(nameof(Library));
    }

    /// <summary>S-04: Public Exam Detail (UC35, UC41, UC43).</summary>
    [HttpGet("exams/{id:long}")]
    public async Task<IActionResult> ExamDetail(long id, CancellationToken cancellationToken)
    {
        var studentId = ResolveStudentId();
        ViewData["ActiveNav"] = "library";
        ViewData["Breadcrumb"] = "Exam Detail";

        try
        {
            var detailTask = _apiClient.GetExamDetailAsync(studentId, id, cancellationToken);
            var bookmarkCountTask = _apiClient.GetBookmarkCountAsync(studentId, cancellationToken);
            await Task.WhenAll(detailTask, bookmarkCountTask);

            ViewData["BookmarkCount"] = await bookmarkCountTask;
            var detail = await detailTask;

            if (detail is null)
            {
                // BR-11 / UC35 Alternative Flow: show clear unavailable state instead of blank 404.
                Response.StatusCode = StatusCodes.Status404NotFound;
                return View(new StudentExamDetailViewModel
                {
                    UnavailableMessage = "This exam is no longer available. It may have been switched to Private or hidden by an administrator (BR-11)."
                });
            }

            ViewData["Breadcrumb"] = detail.Title;
            var model = new StudentExamDetailViewModel
            {
                Exam = detail,
                ReportForm = new CreateErrorReportRequest { ExamId = id }
            };
            return View(model);
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Cannot connect to ExamFlow.API. Please ensure ExamFlow.API is running.";
            return RedirectToAction(nameof(Library));
        }
    }

    /// <summary>S-09: Bookmarked Exams List (UC41) — clean URL backed by Session filter state.</summary>
    [HttpGet("bookmarks")]
    public async Task<IActionResult> Bookmarks(CancellationToken cancellationToken)
    {
        if (Request.Query.Count > 0)
        {
            return RedirectToAction(nameof(Bookmarks));
        }

        var studentId = ResolveStudentId();
        var filter = LoadFromSession<BookmarksFilterState>(BookmarksFilterSessionKey) ?? new BookmarksFilterState();

        var model = new StudentBookmarksViewModel
        {
            SubjectId = filter.SubjectId,
            GradeLevelId = filter.GradeLevelId,
            Keyword = filter.Keyword
        };

        try
        {
            var bookmarksTask = _apiClient.GetBookmarksAsync(studentId, cancellationToken);
            var subjectsTask = _apiClient.GetSubjectsAsync(cancellationToken);
            var gradesTask = _apiClient.GetGradeLevelsAsync(studentId, cancellationToken);

            await Task.WhenAll(bookmarksTask, subjectsTask, gradesTask);

            var allBookmarks = await bookmarksTask;
            model.TotalBookmarkedCount = allBookmarks.Count;
            ViewData["BookmarkCount"] = allBookmarks.Count;
            model.Subjects = (await subjectsTask).Where(s => !s.IsHidden).ToList();
            model.GradeLevels = await gradesTask;

            IEnumerable<PublicExamSummaryDto> filtered = allBookmarks;
            if (filter.SubjectId.HasValue)
            {
                filtered = filtered.Where(b => b.SubjectId == filter.SubjectId.Value);
            }
            if (filter.GradeLevelId.HasValue)
            {
                filtered = filtered.Where(b => b.GradeLevelId == filter.GradeLevelId.Value);
            }
            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var kw = filter.Keyword.Trim();
                filtered = filtered.Where(b =>
                    b.Title.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    b.LecturerName.Contains(kw, StringComparison.OrdinalIgnoreCase));
            }

            model.Bookmarks = filtered.ToList();
        }
        catch (HttpRequestException)
        {
            model.ApiError = "Cannot connect to ExamFlow.API. Please ensure ExamFlow.API is running.";
        }

        ViewData["ActiveNav"] = "bookmarks";
        ViewData["Breadcrumb"] = "Saved Exams (Bookmarks)";
        return View(model);
    }

    /// <summary>UC41: Apply bookmark filters via POST-Redirect-GET to keep URL clean.</summary>
    [HttpPost("bookmarks")]
    [ValidateAntiForgeryToken]
    public IActionResult ApplyBookmarksFilter(long? subjectId, long? gradeLevelId, string? keyword)
    {
        SaveToSession(BookmarksFilterSessionKey, new BookmarksFilterState
        {
            SubjectId = subjectId,
            GradeLevelId = gradeLevelId,
            Keyword = keyword
        });
        return RedirectToAction(nameof(Bookmarks));
    }

    /// <summary>UC41: Reset bookmark filters.</summary>
    [HttpPost("bookmarks/reset")]
    [ValidateAntiForgeryToken]
    public IActionResult ResetBookmarksFilter()
    {
        HttpContext.Session.Remove(BookmarksFilterSessionKey);
        return RedirectToAction(nameof(Bookmarks));
    }

    /// <summary>UC41: Save exam to bookmarks.</summary>
    [HttpPost("exams/{id:long}/bookmark")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Bookmark(long id, string? returnUrl, CancellationToken cancellationToken)
    {
        var studentId = ResolveStudentId();
        try
        {
            var (ok, errorMessage) = await _apiClient.AddBookmarkAsync(studentId, id, cancellationToken);
            TempData[ok ? "SuccessMessage" : "ErrorMessage"] = ok
                ? "Exam saved to your bookmarks."
                : (errorMessage ?? "Could not bookmark this exam.");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Cannot connect to ExamFlow.API. Please ensure ExamFlow.API is running.";
        }

        return RedirectBackOrDetail(id, returnUrl);
    }

    /// <summary>UC41: Remove exam from bookmarks.</summary>
    [HttpPost("exams/{id:long}/unbookmark")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unbookmark(long id, string? returnUrl, CancellationToken cancellationToken)
    {
        var studentId = ResolveStudentId();
        try
        {
            var (ok, errorMessage) = await _apiClient.RemoveBookmarkAsync(studentId, id, cancellationToken);
            TempData[ok ? "SuccessMessage" : "ErrorMessage"] = ok
                ? "Removed from bookmarks."
                : (errorMessage ?? "Bookmark not found.");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Cannot connect to ExamFlow.API. Please ensure ExamFlow.API is running.";
        }

        return RedirectBackOrDetail(id, returnUrl);
    }

    /// <summary>UC43: Submit error report for an exam or specific question.</summary>
    [HttpPost("exams/{id:long}/report")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitReport(long id, CreateErrorReportRequest reportForm, CancellationToken cancellationToken)
    {
        var studentId = ResolveStudentId();
        reportForm.ExamId = id;

        try
        {
            var (success, errorMessage) = await _apiClient.SubmitErrorReportAsync(studentId, reportForm, cancellationToken);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = success
                ? "Error report submitted to the lecturer."
                : (errorMessage ?? "Could not submit error report.");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Cannot connect to ExamFlow.API. Please ensure ExamFlow.API is running.";
        }

        return RedirectToAction(nameof(ExamDetail), new { id });
    }

    private IActionResult RedirectBackOrDetail(long examId, string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction(nameof(ExamDetail), new { id = examId });
    }

    private long ResolveStudentId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (long.TryParse(claim, out var id) && id > 0)
        {
            return id;
        }

        return _configuration.GetValue<long?>("DemoSettings:DefaultStudentId") ?? FallbackDemoStudentId;
    }

    private void SaveToSession<T>(string key, T value)
    {
        HttpContext.Session.SetString(key, JsonSerializer.Serialize(value));
    }

    private T? LoadFromSession<T>(string key)
    {
        var json = HttpContext.Session.GetString(key);
        if (string.IsNullOrWhiteSpace(json))
        {
            return default;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json);
        }
        catch (JsonException)
        {
            HttpContext.Session.Remove(key);
            return default;
        }
    }

    private sealed class BookmarksFilterState
    {
        public long? SubjectId { get; set; }
        public long? GradeLevelId { get; set; }
        public string? Keyword { get; set; }
    }
}
