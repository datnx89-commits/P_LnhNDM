using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.DTOs.Share;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/share")]
public class ShareController : ControllerBase
{
    private readonly IShareService _shareService;

    public ShareController(IShareService shareService)
    {
        _shareService = shareService;
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<ShareResolveResponseDto>> ResolveShareSlug(string slug, CancellationToken cancellationToken)
        => Ok(await _shareService.ResolveSlugAsync(slug, cancellationToken));

    [HttpGet("{slug}/pdf")]
    public async Task<IActionResult> ExportPublicExamPdf(string slug, CancellationToken cancellationToken)
    {
        ExportedFileResultDto file = await _shareService.ExportPublicExamPdfAsync(slug, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("{slug}/qr-png")]
    public async Task<IActionResult> ExportShareQrPng(
        string slug,
        [FromQuery] string? origin = null,
        CancellationToken cancellationToken = default)
    {
        string? safeOrigin = !string.IsNullOrWhiteSpace(origin)
            && Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            ? uri.GetLeftPart(UriPartial.Authority)
            : null;
        string baseUrl = safeOrigin ?? Request.Headers.Origin.FirstOrDefault() ?? $"{Request.Scheme}://{Request.Host}";
        ExportedFileResultDto file = await _shareService.ExportShareQrPngAsync(slug, baseUrl, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
