using System.Security.Claims;
using ExamFlow.Application.Common;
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
    private const long MaxAvatarBytes = 2 * 1024 * 1024;
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    private readonly IProfileService _profileService;
    private readonly IWebHostEnvironment _environment;

    public MeProfileController(IProfileService profileService, IWebHostEnvironment environment)
    {
        _profileService = profileService;
        _environment = environment;
    }

    [HttpGet("/api/me/profile")]
    public async Task<ActionResult<UserProfileResponseDto>> GetProfile(CancellationToken cancellationToken)
    {
        long userId = GetCurrentUserId();
        UserProfileResponseDto result = await _profileService.GetProfileAsync(userId, cancellationToken);
        return Ok(result);
    }

    [HttpPatch("/api/me/profile")]
    public async Task<ActionResult<UserProfileResponseDto>> UpdateProfile([FromBody] UpdateProfileRequestDto request, CancellationToken cancellationToken)
    {
        long userId = GetCurrentUserId();
        UserProfileResponseDto result = await _profileService.UpdateProfileAsync(userId, request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("/api/me/avatar")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<UserProfileResponseDto>> UploadAvatar(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new AppException(400, "Vui lòng chọn một tệp ảnh hợp lệ.");
        }

        if (file.Length > MaxAvatarBytes)
        {
            throw new AppException(400, "Kích thước ảnh đại diện tối đa là 2MB.");
        }

        string extension = Path.GetExtension(file.FileName);
        if (!AllowedImageExtensions.Contains(extension) || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            throw new AppException(400, "Chỉ hỗ trợ định dạng ảnh JPG, PNG, WEBP hoặc GIF.");
        }

        long userId = GetCurrentUserId();
        string webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
        string uploadDir = Path.Combine(webRoot, "uploads", "avatars");
        Directory.CreateDirectory(uploadDir);

        // shortcut: lưu ảnh trên thư mục local wwwroot/uploads/avatars; chuyển sang Azure Blob / S3 khi deploy nhiều server.
        string fileName = $"user-{userId}-{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        string fullPath = Path.Combine(uploadDir, fileName);

        await using (FileStream stream = System.IO.File.Create(fullPath))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        string avatarUrl = $"{Request.Scheme}://{Request.Host}/uploads/avatars/{fileName}";
        UserProfileResponseDto result = await _profileService.UpdateAvatarAsync(userId, avatarUrl, cancellationToken);
        return Ok(result);
    }

    [HttpPut("/api/me/password")]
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
