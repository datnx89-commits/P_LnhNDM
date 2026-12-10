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
    public async Task<IActionResult> Index(string? shareSlug)
    {
        var slug = shareSlug ?? "ham-so-bac-hai-10a";
        ViewData["ShareSlug"] = slug;
        ViewBag.ShareInfo = await _catalogApi.ResolveShareAsync(slug);
        return View();
    }
}
