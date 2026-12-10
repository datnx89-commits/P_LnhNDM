using ExamFlow.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.Web.Controllers;

public class LecturerController : Controller
{
    private readonly ILecturerApiService _lecturerApi;
    private readonly IPublicCatalogApiService _catalogApi;

    public LecturerController(ILecturerApiService lecturerApi, IPublicCatalogApiService catalogApi)
    {
        _lecturerApi = lecturerApi;
        _catalogApi = catalogApi;
    }
    [HttpGet("/lecturer/dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var dashboard = await _lecturerApi.GetDashboardAsync();
        return View(dashboard);
    }

    [HttpGet("/lecturer/repository")]
    public async Task<IActionResult> Repository(string? q, int? folderId, string? visibility)
    {
        ViewBag.Folders = await _lecturerApi.GetFolderTreeAsync();
        ViewBag.Exams = await _lecturerApi.GetExamsAsync(q, folderId, visibility);
        ViewBag.Query = q;
        ViewBag.FolderId = folderId;
        ViewBag.Visibility = visibility;
        return View();
    }

    [HttpGet("/lecturer/exams/new")]
    [HttpGet("/lecturer/exams/{examId:long}/edit")]
    public IActionResult ExamEditor(long? examId)
    {
        ViewData["ExamId"] = examId;
        return View();
    }

    [HttpGet("/lecturer/exams/{examId:long?}")]
    public IActionResult ExamDetail(long? examId)
    {
        ViewData["ExamId"] = examId ?? 1;
        return View();
    }

    [HttpGet("/lecturer/syntax-guide")]
    public IActionResult SyntaxGuide() => View();

    [HttpGet("/lecturer/print-settings")]
    public async Task<IActionResult> PrintSettings()
    {
        ViewBag.Templates = await _lecturerApi.GetHeaderTemplatesAsync();
        ViewBag.Presets = await _lecturerApi.GetPrintPresetsAsync();
        return View();
    }

    [HttpGet("/lecturer/answer-sheets")]
    public IActionResult AnswerSheets() => View();

    [HttpGet("/lecturer/collections")]
    public async Task<IActionResult> Collections()
    {
        ViewBag.Collections = await _lecturerApi.GetCollectionsAsync();
        return View();
    }

    [HttpGet("/lecturer/collections/{collectionId:long?}")]
    public IActionResult CollectionDetail(long? collectionId)
    {
        ViewData["CollectionId"] = collectionId ?? 1;
        return View();
    }

    [HttpGet("/lecturer/trash")]
    public async Task<IActionResult> Trash()
    {
        ViewBag.Trash = await _lecturerApi.GetTrashAsync();
        return View();
    }

    [HttpGet("/lecturer/public-stats")]
    public IActionResult PublicStats() => View();

    [HttpGet("/lecturer/error-reports")]
    public async Task<IActionResult> ErrorReports()
    {
        ViewBag.Reports = await _lecturerApi.GetErrorReportsAsync();
        return View();
    }
}
