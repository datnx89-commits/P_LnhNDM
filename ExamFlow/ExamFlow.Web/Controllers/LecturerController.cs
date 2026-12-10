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
    public IActionResult Repository() => View();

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
    public IActionResult PrintSettings() => View();

    [HttpGet("/lecturer/answer-sheets")]
    public IActionResult AnswerSheets() => View();

    [HttpGet("/lecturer/collections")]
    public IActionResult Collections() => View();

    [HttpGet("/lecturer/collections/{collectionId:long?}")]
    public IActionResult CollectionDetail(long? collectionId)
    {
        ViewData["CollectionId"] = collectionId ?? 1;
        return View();
    }

    [HttpGet("/lecturer/trash")]
    public IActionResult Trash() => View();

    [HttpGet("/lecturer/public-stats")]
    public IActionResult PublicStats() => View();

    [HttpGet("/lecturer/error-reports")]
    public IActionResult ErrorReports() => View();
}
