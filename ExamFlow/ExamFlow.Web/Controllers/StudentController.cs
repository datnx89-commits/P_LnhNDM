using ExamFlow.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.Web.Controllers;

public class StudentController : Controller
{
    private readonly IStudentApiService _studentApi;
    private readonly IPublicCatalogApiService _catalogApi;

    public StudentController(IStudentApiService studentApi, IPublicCatalogApiService catalogApi)
    {
        _studentApi = studentApi;
        _catalogApi = catalogApi;
    }
    [HttpGet("/student/dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var dashboard = await _studentApi.GetDashboardAsync();
        return View(dashboard);
    }

    [HttpGet("/student/library")]
    public async Task<IActionResult> Library(string? q, int? subjectId, int? gradeLevelId)
    {
        ViewBag.Subjects = await _catalogApi.GetSubjectsAsync();
        ViewBag.GradeLevels = await _catalogApi.GetGradeLevelsAsync();
        ViewBag.Exams = await _studentApi.GetPublicLibraryAsync(q, subjectId, gradeLevelId);
        ViewBag.Query = q;
        ViewBag.SubjectId = subjectId;
        ViewBag.GradeLevelId = gradeLevelId;
        return View();
    }

    [HttpGet("/student/collections/{collectionId:long?}")]
    public IActionResult CollectionDetail(long? collectionId)
    {
        ViewData["CollectionId"] = collectionId ?? 1;
        return View();
    }

    [HttpGet("/student/exams/{examId:long?}")]
    public IActionResult ExamDetail(long? examId)
    {
        ViewData["ExamId"] = examId ?? 1;
        return View();
    }

    [HttpGet("/student/exams/{examId:long?}/offline-check")]
    public IActionResult OfflineCheck(long? examId)
    {
        ViewData["ExamId"] = examId ?? 1;
        return View();
    }

    [HttpGet("/student/exams/{examId:long?}/take")]
    public IActionResult TakeExam(long? examId)
    {
        ViewData["ExamId"] = examId ?? 1;
        return View();
    }

    [HttpGet("/student/attempts/{attemptId:long?}/result")]
    public IActionResult AttemptResult(long? attemptId)
    {
        ViewData["AttemptId"] = attemptId ?? 1;
        return View();
    }

    [HttpGet("/student/history")]
    public async Task<IActionResult> History()
    {
        ViewBag.History = await _studentApi.GetHistoryAsync();
        return View();
    }

    [HttpGet("/student/bookmarks")]
    public async Task<IActionResult> Bookmarks()
    {
        ViewBag.Bookmarks = await _studentApi.GetBookmarksAsync();
        return View();
    }

    [HttpGet("/student/statistics")]
    public IActionResult Statistics() => View();

    [HttpGet("/student/reports")]
    public async Task<IActionResult> Reports()
    {
        ViewBag.Reports = await _studentApi.GetMyReportsAsync();
        return View();
    }
}
