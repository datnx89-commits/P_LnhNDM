using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ExamFlow.Application.DTOs.Catalog;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/catalog")]
public class CatalogController : ControllerBase
{
    private readonly ICatalogService _catalogService;

    public CatalogController(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    /// <summary>Endpoint #17: Composite active subjects &amp; grade levels with ETag caching.</summary>
    [HttpGet("metadata")]
    public async Task<ActionResult<CatalogMetadataResponseDto>> GetMetadata(CancellationToken cancellationToken)
    {
        var metadata = await _catalogService.GetMetadataAsync(cancellationToken);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(metadata))));
        var etag = $"\"{hash[..16]}\"";

        Response.Headers.CacheControl = "public, max-age=300";
        Response.Headers.ETag = etag;

        if (Request.Headers.IfNoneMatch.ToString() == etag)
        {
            return StatusCode(StatusCodes.Status304NotModified);
        }

        return Ok(metadata);
    }
}
