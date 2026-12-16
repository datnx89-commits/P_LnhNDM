using ExamFlow.Application.DTOs.Catalog;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/catalog")]
public class CatalogController : ControllerBase
{
    private readonly ICatalogService _catalogService;

    public CatalogController(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [HttpGet("/api/catalog/metadata")]
    public async Task<ActionResult<CatalogMetadataResponseDto>> GetMetadata(CancellationToken cancellationToken)
    {
        return Ok(await _catalogService.GetMetadataAsync(cancellationToken));
    }
}
