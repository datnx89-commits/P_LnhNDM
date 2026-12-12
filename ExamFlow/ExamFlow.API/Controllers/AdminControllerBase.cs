using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "ADMIN")]
public abstract class AdminControllerBase : ControllerBase
{
    protected long GetCurrentActorId()
    {
        return long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    protected string? GetClientIpAddress()
    {
        string? forwarded = Request.Headers["X-Forwarded-For"].FirstOrDefault();
        string? rawIp = !string.IsNullOrWhiteSpace(forwarded)
            ? forwarded.Split(',')[0].Trim()
            : HttpContext.Connection.RemoteIpAddress?.ToString();

        if (string.IsNullOrWhiteSpace(rawIp))
        {
            return null;
        }

        return rawIp.Length <= 45 ? rawIp : rawIp[..45];
    }
}
