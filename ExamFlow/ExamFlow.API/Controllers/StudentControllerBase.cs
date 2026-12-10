using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

public abstract class StudentControllerBase : ControllerBase
{
    protected long ResolveStudentId(long? headerStudentId)
    {
        var claimValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (long.TryParse(claimValue, out var claimId) && claimId > 0)
        {
            return claimId;
        }

        return headerStudentId ?? 0;
    }

    protected ObjectResult ProblemResponse(int statusCode, string code, string title, string detail)
    {
        var problem = new ProblemDetails
        {
            Type = $"https://examflow.local/errors/{code.ToLowerInvariant().Replace('_', '-')}",
            Title = title,
            Status = statusCode,
            Detail = detail
        };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = HttpContext?.TraceIdentifier ?? string.Empty;

        return new ObjectResult(problem)
        {
            StatusCode = statusCode,
            ContentTypes = { "application/problem+json" }
        };
    }
}
