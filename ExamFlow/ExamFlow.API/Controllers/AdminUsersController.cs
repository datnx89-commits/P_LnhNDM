using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[Route("api/admin/users")]
public class AdminUsersController : AdminControllerBase
{
    private readonly IAdminUserService _userService;

    public AdminUsersController(IAdminUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<AdminUserDto>>> GetUsers(
        [FromQuery] string? role,
        [FromQuery] string? status,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sort = "-createdAt",
        CancellationToken cancellationToken = default)
    {
        PagedResultDto<AdminUserDto> result = await _userService.GetUsersAsync(new AdminUserQueryDto
        {
            Role = role,
            Status = status,
            Q = q,
            Page = page,
            PageSize = pageSize,
            Sort = sort
        }, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<AdminUserDto>> CreateUser(
        [FromBody] AdminCreateUserRequestDto request,
        CancellationToken cancellationToken)
    {
        AdminUserDto created = await _userService.CreateUserAsync(
            GetCurrentActorId(),
            GetClientIpAddress(),
            request,
            cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPatch("{id:long}")]
    public async Task<ActionResult<AdminUserDto>> UpdateUser(
        long id,
        [FromBody] AdminUpdateUserRequestDto request,
        CancellationToken cancellationToken)
    {
        //Đổi vai trò / sửa thông tin
        AdminUserDto updated = await _userService.UpdateUserAsync(
            GetCurrentActorId(),
            GetClientIpAddress(),
            id,
            request,
            cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:long}/status")]
    public async Task<ActionResult<AdminUserDto>> UpdateUserStatus(
        long id,
        [FromBody] AdminUpdateUserStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        //Khóa / mở khóa
        AdminUserDto updated = await _userService.UpdateUserStatusAsync(
            GetCurrentActorId(),
            GetClientIpAddress(),
            id,
            request,
            cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:long}")]
    //chặn tự xóa, bảo vệ tài khoản admin theo quyền
    public async Task<IActionResult> DeleteUser(long id, CancellationToken cancellationToken)
    {
        await _userService.DeleteUserAsync(
            GetCurrentActorId(),
            GetClientIpAddress(),
            id,
            cancellationToken);
        return NoContent();
    }
}
