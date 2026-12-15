using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/mock/grade-levels")]
public sealed class MockGradeLevelsController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new[]
        {
            new
            {
                id = 1,
                code = "G10",
                name = "Lớp 10",
                isHidden = false,
                sortOrder = 1
            }
        });
    }
}
