using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/grade-levels")]
public sealed class MockGradeLevelsController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new[]
        {
            new { id = 1, code = "G10", name = "Lớp 10", isHidden = false, sortOrder = 1 },
            new { id = 2, code = "G11", name = "Lớp 11", isHidden = false, sortOrder = 2 },
            new { id = 3, code = "G12", name = "Lớp 12", isHidden = false, sortOrder = 3 },
            new { id = 4, code = "G09", name = "Lớp 9", isHidden = false, sortOrder = 4 },
            new { id = 5, code = "UNI", name = "Đại học", isHidden = false, sortOrder = 5 }
        });
    }
}
