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
    public async Task<ActionResult<List<HeaderTemplateDto>>> GetHeaderTemplates([FromQuery] string? q, CancellationToken cancellationToken)
        => Ok(await _printTemplateService.GetHeaderTemplatesAsync(GetCurrentUserId(), q, cancellationToken));

    [HttpPost("header-templates")]
    public async Task<ActionResult<HeaderTemplateDto>> CreateHeaderTemplate([FromBody] SaveHeaderTemplateRequestDto request, CancellationToken cancellationToken)
    {
        HeaderTemplateDto created = await _printTemplateService.CreateHeaderTemplateAsync(GetCurrentUserId(), request, cancellationToken);
        return Created($"/api/lecturer/header-templates/{created.Id}", created);
    }

    [HttpPut("header-templates/{id:long}")]
    public async Task<ActionResult<HeaderTemplateDto>> UpdateHeaderTemplate(long id, [FromBody] SaveHeaderTemplateRequestDto request, CancellationToken cancellationToken)
        => Ok(await _printTemplateService.UpdateHeaderTemplateAsync(GetCurrentUserId(), id, request, cancellationToken));

    [HttpPatch("header-templates/{id:long}/default")]
    public async Task<ActionResult<HeaderTemplateDto>> SetDefaultHeaderTemplate(long id, CancellationToken cancellationToken)
        => Ok(await _printTemplateService.SetDefaultHeaderTemplateAsync(GetCurrentUserId(), id, cancellationToken));

    [HttpPost("header-templates/{id:long}/clone")]
    public async Task<ActionResult<HeaderTemplateDto>> CloneHeaderTemplate(long id, CancellationToken cancellationToken)
        => Ok(await _printTemplateService.CloneHeaderTemplateAsync(GetCurrentUserId(), id, cancellationToken));

    [HttpGet("header-templates/{id:long}/usage")]
    public async Task<ActionResult<List<TemplateUsageItemDto>>> GetHeaderTemplateUsage(long id, CancellationToken cancellationToken)
        => Ok(await _printTemplateService.GetHeaderTemplateUsageAsync(GetCurrentUserId(), id, cancellationToken));

    [HttpDelete("header-templates/{id:long}")]
    public async Task<IActionResult> DeleteHeaderTemplate(long id, CancellationToken cancellationToken)
    {
        await _printTemplateService.DeleteHeaderTemplateAsync(GetCurrentUserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpGet("print-layout-presets")]
    public async Task<ActionResult<List<PrintLayoutPresetDto>>> GetPrintLayoutPresets(
        [FromQuery] string? q,
        [FromQuery] string? paperSize,
        [FromQuery] byte? columnCount,
        CancellationToken cancellationToken)
        => Ok(await _printTemplateService.GetPrintLayoutPresetsAsync(GetCurrentUserId(), q, paperSize, columnCount, cancellationToken));

    [HttpPost("print-layout-presets")]
    public async Task<ActionResult<PrintLayoutPresetDto>> CreatePrintLayoutPreset([FromBody] SavePrintLayoutPresetRequestDto request, CancellationToken cancellationToken)
    {
        PrintLayoutPresetDto created = await _printTemplateService.CreatePrintLayoutPresetAsync(GetCurrentUserId(), request, cancellationToken);
        return Created($"/api/lecturer/print-layout-presets/{created.Id}", created);
    }

    [HttpPut("print-layout-presets/{id:long}")]
    public async Task<ActionResult<PrintLayoutPresetDto>> UpdatePrintLayoutPreset(long id, [FromBody] SavePrintLayoutPresetRequestDto request, CancellationToken cancellationToken)
        => Ok(await _printTemplateService.UpdatePrintLayoutPresetAsync(GetCurrentUserId(), id, request, cancellationToken));

    [HttpPatch("print-layout-presets/{id:long}/default")]
    public async Task<ActionResult<PrintLayoutPresetDto>> SetDefaultPrintLayoutPreset(long id, CancellationToken cancellationToken)
        => Ok(await _printTemplateService.SetDefaultPrintLayoutPresetAsync(GetCurrentUserId(), id, cancellationToken));

    [HttpPost("print-layout-presets/{id:long}/clone")]
    public async Task<ActionResult<PrintLayoutPresetDto>> ClonePrintLayoutPreset(long id, CancellationToken cancellationToken)
        => Ok(await _printTemplateService.ClonePrintLayoutPresetAsync(GetCurrentUserId(), id, cancellationToken));

    [HttpGet("print-layout-presets/{id:long}/usage")]
    public async Task<ActionResult<List<TemplateUsageItemDto>>> GetPrintLayoutPresetUsage(long id, CancellationToken cancellationToken)
        => Ok(await _printTemplateService.GetPrintLayoutPresetUsageAsync(GetCurrentUserId(), id, cancellationToken));

    [HttpPost("print-layout-presets/{id:long}/preview-pdf")]
    public async Task<IActionResult> PreviewPrintLayoutPresetPdf(long id, [FromQuery] long? headerTemplateId, CancellationToken cancellationToken)
    {
        ExportedFileResultDto exported = await _printTemplateService.PreviewPrintLayoutPresetPdfAsync(GetCurrentUserId(), id, headerTemplateId, cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    [HttpDelete("print-layout-presets/{id:long}")]
    public async Task<IActionResult> DeletePrintLayoutPreset(long id, CancellationToken cancellationToken)
    {
        await _printTemplateService.DeletePrintLayoutPresetAsync(GetCurrentUserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpGet("answer-sheets/exams")]
    public async Task<ActionResult<List<AnswerSheetExamOptionDto>>> GetAnswerSheetExams(CancellationToken cancellationToken)
        => Ok(await _printTemplateService.GetAnswerSheetExamsAsync(GetCurrentUserId(), cancellationToken));

    [HttpPost("answer-sheets/export-pdf")]
    public async Task<IActionResult> ExportAnswerSheetPdf([FromBody] ExportAnswerSheetPdfRequestDto request, CancellationToken cancellationToken)
    {
        ExportedFileResultDto exported = await _printTemplateService.ExportAnswerSheetPdfAsync(GetCurrentUserId(), request, cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    [HttpPost("answer-sheets/export-key-pdf")]
    public async Task<IActionResult> ExportAnswerSheetKeyPdf([FromBody] ExportOmrKeyRequestDto request, CancellationToken cancellationToken)
    {
        ExportedFileResultDto exported = await _printTemplateService.ExportAnswerSheetKeyPdfAsync(GetCurrentUserId(), request, cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    [HttpPost("answer-sheets/export-batch-pdf")]
    public async Task<IActionResult> ExportAnswerSheetBatchPdf([FromBody] ExportOmrBatchRequestDto request, CancellationToken cancellationToken)
    {
        ExportedFileResultDto exported = await _printTemplateService.ExportAnswerSheetBatchPdfAsync(GetCurrentUserId(), request, cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    [HttpGet("answer-sheets/exams/{examId:long}/key-csv")]
    public async Task<IActionResult> ExportAnswerSheetKeyCsv(long examId, CancellationToken cancellationToken)
    {
        ExportedFileResultDto exported = await _printTemplateService.ExportAnswerSheetKeyCsvAsync(GetCurrentUserId(), examId, cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    private long GetCurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
