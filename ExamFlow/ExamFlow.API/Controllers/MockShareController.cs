using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/mock/share")]
public sealed class MockShareController : ControllerBase
{
    [HttpGet("{shareSlug}")]
    public IActionResult Get(string shareSlug)
    {
        return Ok(new
        {
            resourceType = "EXAM",
            examId = (int?)1,
            collectionId = (int?)null,
            title = "Đề Toán mẫu",
            subjectName = "Toán",
            gradeLevelName = "Lớp 10",
            paperSize = "A4",
            durationMinutes = (int?)45,
            questionCount = (int?)1,
            shareSlug
        });
    }
}
