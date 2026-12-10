using ExamFlow.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.Web.Controllers;

public class ShareController : Controller
{
    private readonly IPublicCatalogApiService _catalogApi;

    public ShareController(IPublicCatalogApiService catalogApi)
    {
        _catalogApi = catalogApi;
    }

    [HttpGet("/share/{shareSlug?}")]
    public IActionResult Index(string? shareSlug)
    {
        ViewData["ShareSlug"] = shareSlug ?? "ham-so-bac-hai-10a";
        return View();
    }
}
