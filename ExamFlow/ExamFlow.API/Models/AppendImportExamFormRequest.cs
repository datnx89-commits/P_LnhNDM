using Microsoft.AspNetCore.Http;

namespace ExamFlow.API.Models;

public class AppendImportExamFormRequest
{
    public IFormFile? File { get; set; }
}
