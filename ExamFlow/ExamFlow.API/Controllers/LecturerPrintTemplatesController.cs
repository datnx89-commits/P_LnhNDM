using System.Security.Claims;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "LECTURER")]
[Route("api/lecturer")]
public class LecturerPrintTemplatesController : ControllerBase
{
    private readonly IPrintTemplateService _printTemplateService;

    public LecturerPrintTemplatesController(IPrintTemplateService printTemplateService)
    {
        _printTemplateService = printTemplateService;
    }

    [HttpGet("header-templates")]
    public async Task<ActionResult<List<HeaderTemplateDto>>> GetHeaderTemplates(CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        List<HeaderTemplateDto> list = await _printTemplateService.GetHeaderTemplatesAsync(lecturerId, cancellationToken);
        return Ok(list);
    }

    [HttpPost("header-templates")]
    public async Task<ActionResult<HeaderTemplateDto>> CreateHeaderTemplate(
        [FromBody] SaveHeaderTemplateRequestDto request,
        CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        HeaderTemplateDto created = await _printTemplateService.CreateHeaderTemplateAsync(lecturerId, request, cancellationToken);
        return Created($"/api/lecturer/header-templates/{created.Id}", created);
    }

    [HttpPut("header-templates/{id:long}")]
    public async Task<ActionResult<HeaderTemplateDto>> UpdateHeaderTemplate(
        long id,
        [FromBody] SaveHeaderTemplateRequestDto request,
        CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        HeaderTemplateDto updated = await _printTemplateService.UpdateHeaderTemplateAsync(lecturerId, id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("header-templates/{id:long}")]
    public async Task<IActionResult> DeleteHeaderTemplate(long id, CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        await _printTemplateService.DeleteHeaderTemplateAsync(lecturerId, id, cancellationToken);
        return NoContent();
    }

    [HttpGet("print-layout-presets")]
    public async Task<ActionResult<List<PrintLayoutPresetDto>>> GetPrintLayoutPresets(CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        List<PrintLayoutPresetDto> list = await _printTemplateService.GetPrintLayoutPresetsAsync(lecturerId, cancellationToken);
        return Ok(list);
    }

    [HttpPost("print-layout-presets")]
    public async Task<ActionResult<PrintLayoutPresetDto>> CreatePrintLayoutPreset(
        [FromBody] SavePrintLayoutPresetRequestDto request,
        CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        PrintLayoutPresetDto created = await _printTemplateService.CreatePrintLayoutPresetAsync(lecturerId, request, cancellationToken);
        return Created($"/api/lecturer/print-layout-presets/{created.Id}", created);
    }

    [HttpPut("print-layout-presets/{id:long}")]
    public async Task<ActionResult<PrintLayoutPresetDto>> UpdatePrintLayoutPreset(
        long id,
        [FromBody] SavePrintLayoutPresetRequestDto request,
        CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        PrintLayoutPresetDto updated = await _printTemplateService.UpdatePrintLayoutPresetAsync(lecturerId, id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("print-layout-presets/{id:long}")]
    public async Task<IActionResult> DeletePrintLayoutPreset(long id, CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        await _printTemplateService.DeletePrintLayoutPresetAsync(lecturerId, id, cancellationToken);
        return NoContent();
    }

    [HttpPost("answer-sheets/export-pdf")]
    public async Task<IActionResult> ExportAnswerSheetPdf(
        [FromBody] ExportAnswerSheetPdfRequestDto request,
        CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        ExportedFileResultDto exported = await _printTemplateService.ExportAnswerSheetPdfAsync(lecturerId, request, cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    private long GetCurrentUserId()
    {
        return long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
