using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.Web.Controllers;

public class ShareController : Controller
{
    [HttpGet("/share/{shareSlug?}")]
    public IActionResult Index(string? shareSlug)
    {
        ViewData["ShareSlug"] = shareSlug ?? "ham-so-bac-hai-10a";
        return View();
    }
}
