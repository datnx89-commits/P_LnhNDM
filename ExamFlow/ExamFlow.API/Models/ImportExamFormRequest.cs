using Microsoft.AspNetCore.Http;

namespace ExamFlow.API.Models;

public class ImportExamFormRequest
{
    public IFormFile? File { get; set; }

    public long FolderId { get; set; }

    public string? Title { get; set; }

    public string? MaterialType { get; set; }

    public string? DefaultPaperSize { get; set; }

    public long? HeaderTemplateId { get; set; }

    public long? PrintLayoutPresetId { get; set; }
}
