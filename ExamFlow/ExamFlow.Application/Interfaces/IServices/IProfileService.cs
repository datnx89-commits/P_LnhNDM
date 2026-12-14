using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Application.DTOs.Profile;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IProfileService
{
    Task<UserProfileResponseDto> GetProfileAsync(long userId, CancellationToken cancellationToken = default);

    Task<UserProfileResponseDto> UpdateProfileAsync(long userId, UpdateProfileRequestDto request, CancellationToken cancellationToken = default);

    Task<UserProfileResponseDto> UpdateAvatarAsync(long userId, string avatarUrl, CancellationToken cancellationToken = default);

    Task<MessageResponseDto> ChangePasswordAsync(long userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default);
}
