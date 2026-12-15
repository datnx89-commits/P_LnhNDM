using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/mock/subjects")]
public sealed class MockSubjectsController : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll()
    {
        return Ok(new[]
        {
            new
            {
                id = 1,
                code = "MATH",
                name = "Toán",
                isHidden = false,
                sortOrder = 1
            }
        });
    }
}
