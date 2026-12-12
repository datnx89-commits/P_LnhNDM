using ExamFlow.Application.DTOs.Catalog;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/catalog")]
public class CatalogController : ControllerBase
{
    private readonly ICatalogService _catalogService;

    public CatalogController(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [HttpGet("metadata")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<ActionResult<CatalogMetadataDto>> GetMetadata(CancellationToken cancellationToken)
    {
        CatalogMetadataDto result = await _catalogService.GetMetadataAsync(cancellationToken);
        return Ok(result);
    }
}
