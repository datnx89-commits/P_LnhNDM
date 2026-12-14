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
    {
        ShareResolveResponseDto result = await _shareService.ResolveSlugAsync(slug, cancellationToken);
        return Ok(result);
    }
}
