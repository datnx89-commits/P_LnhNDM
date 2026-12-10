using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/subjects")]
public sealed class MockSubjectsController : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll()
    {
        return Ok(new[]
        {
            new { id = 1, code = "MATH", name = "Toán học", isHidden = false, sortOrder = 1 },
            new { id = 2, code = "PHYS", name = "Vật lý", isHidden = false, sortOrder = 2 },
            new { id = 3, code = "CHEM", name = "Hóa học", isHidden = false, sortOrder = 3 },
            new { id = 4, code = "ENG", name = "Tiếng Anh", isHidden = false, sortOrder = 4 },
            new { id = 5, code = "LIT", name = "Ngữ văn", isHidden = false, sortOrder = 5 },
            new { id = 6, code = "IT", name = "Tin học", isHidden = false, sortOrder = 6 }
        });
    }
}
