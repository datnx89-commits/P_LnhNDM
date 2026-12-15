using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IAdminUserService
{
    Task<PagedResultDto<AdminUserDto>> GetUsersAsync(AdminUserQueryDto query, CancellationToken cancellationToken = default);

    Task<AdminUserDto> CreateUserAsync(
        long actorId,
        string? ipAddress,
        AdminCreateUserRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AdminUserDto> UpdateUserAsync(
        long actorId,
        string? ipAddress,
        long targetUserId,
        AdminUpdateUserRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AdminUserDto> UpdateUserStatusAsync(
        long actorId,
        string? ipAddress,
        long targetUserId,
        AdminUpdateUserStatusRequestDto request,
        CancellationToken cancellationToken = default);

    Task DeleteUserAsync(
        long actorId,
        string? ipAddress,
        long targetUserId,
        CancellationToken cancellationToken = default);
}
