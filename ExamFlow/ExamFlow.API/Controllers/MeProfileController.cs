using System.Security.Claims;
using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Application.DTOs.Profile;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/me")]
public class MeProfileController : ControllerBase
{
    private readonly IProfileService _profileService;

    public MeProfileController(IProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet("profile")]
    public async Task<ActionResult<UserProfileResponseDto>> GetProfile(CancellationToken cancellationToken)
    {
        long userId = GetCurrentUserId();
        UserProfileResponseDto result = await _profileService.GetProfileAsync(userId, cancellationToken);
        return Ok(result);
    }

    [HttpPatch("profile")]
    public async Task<ActionResult<UserProfileResponseDto>> UpdateProfile([FromBody] UpdateProfileRequestDto request, CancellationToken cancellationToken)
    {
        long userId = GetCurrentUserId();
        UserProfileResponseDto result = await _profileService.UpdateProfileAsync(userId, request, cancellationToken);
        return Ok(result);
    }

    [HttpPut("password")]
    public async Task<ActionResult<MessageResponseDto>> ChangePassword([FromBody] ChangePasswordRequestDto request, CancellationToken cancellationToken)
    {
        long userId = GetCurrentUserId();
        MessageResponseDto result = await _profileService.ChangePasswordAsync(userId, request, cancellationToken);
        return Ok(result);
    }

    private long GetCurrentUserId()
    {
        return long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
