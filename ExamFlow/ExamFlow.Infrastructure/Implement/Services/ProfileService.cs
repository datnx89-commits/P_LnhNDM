using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Application.DTOs.Profile;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class ProfileService : IProfileService
{
    private readonly IUserRepository _userRepository;
    private readonly IUserOauthAccountRepository _oauthRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IPasswordHasherService _passwordHasher;

    public ProfileService(
        IUserRepository userRepository,
        IUserOauthAccountRepository oauthRepository,
        IUserSessionRepository sessionRepository,
        IPasswordHasherService passwordHasher)
    {
        _userRepository = userRepository;
        _oauthRepository = oauthRepository;
        _sessionRepository = sessionRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<UserProfileResponseDto> GetProfileAsync(long userId, CancellationToken cancellationToken = default)
    {
        User? user = await _userRepository.GetByIdReadOnlyAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new AppException(404, "Không tìm thấy thông tin người dùng.");
        }

        UserOauthAccount? googleAccount = await _oauthRepository.GetByUserIdAndProviderAsync(userId, "GOOGLE", cancellationToken);
        return MapToProfileDto(user, googleAccount?.ProviderEmail);
    }

    public async Task<UserProfileResponseDto> UpdateProfileAsync(
        long userId,
        UpdateProfileRequestDto request,
        CancellationToken cancellationToken = default)
    {
        string fullName = (request.FullName ?? string.Empty).Trim();
        if (fullName.Length < 2)
        {
            throw new AppException(400, "Họ và tên cần có tối thiểu 2 ký tự.");
        }

        User? user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new AppException(404, "Không tìm thấy thông tin người dùng.");
        }

        user.FullName = fullName;
        user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        user.AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl) ? null : request.AvatarUrl.Trim();
        user.UpdatedAt = DateTime.UtcNow;

        await _userRepository.SaveChangesAsync(cancellationToken);

        UserOauthAccount? googleAccount = await _oauthRepository.GetByUserIdAndProviderAsync(userId, "GOOGLE", cancellationToken);
        return MapToProfileDto(user, googleAccount?.ProviderEmail);
    }

    public async Task<UserProfileResponseDto> UpdateAvatarAsync(
        long userId,
        string avatarUrl,
        CancellationToken cancellationToken = default)
    {
        User? user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new AppException(404, "Không tìm thấy thông tin người dùng.");
        }

        user.AvatarUrl = avatarUrl;
        user.UpdatedAt = DateTime.UtcNow;
        await _userRepository.SaveChangesAsync(cancellationToken);

        UserOauthAccount? googleAccount = await _oauthRepository.GetByUserIdAndProviderAsync(userId, "GOOGLE", cancellationToken);
        return MapToProfileDto(user, googleAccount?.ProviderEmail);
    }

    public async Task<MessageResponseDto> ChangePasswordAsync(
        long userId,
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken = default)
    {
        User? user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new AppException(404, "Không tìm thấy thông tin người dùng.");
        }

        if (string.IsNullOrEmpty(user.PasswordHash))
        {
            throw new AppException(400, "Tài khoản này đăng nhập bằng Google, chưa thiết lập mật khẩu.");
        }

        if (!_passwordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
        {
            throw new AppException(400, "Mật khẩu hiện tại không chính xác.");
        }

        if (string.IsNullOrEmpty(request.NewPassword)
            || request.NewPassword.Length < 8
            || !request.NewPassword.Any(char.IsUpper)
            || !request.NewPassword.Any(char.IsLower)
            || !request.NewPassword.Any(char.IsDigit))
        {
            throw new AppException(400, "Mật khẩu mới cần tối thiểu 8 ký tự, gồm chữ hoa, chữ thường và chữ số.");
        }

        if (request.CurrentPassword == request.NewPassword)
        {
            throw new AppException(400, "Mật khẩu mới phải khác mật khẩu hiện tại.");
        }

        DateTime nowUtc = DateTime.UtcNow;
        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        user.TokenVersion += 1;
        user.UpdatedAt = nowUtc;

        await _sessionRepository.RevokeAllByUserIdAsync(user.Id, nowUtc, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return new MessageResponseDto
        {
            Message = "Đổi mật khẩu thành công. Vui lòng đăng nhập lại trên các thiết bị khác."
        };
    }

    private static UserProfileResponseDto MapToProfileDto(User user, string? googleEmail)
    {
        return new UserProfileResponseDto
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Phone = user.Phone,
            AvatarUrl = user.AvatarUrl,
            Role = user.Role,
            Status = user.Status,
            HasPassword = !string.IsNullOrEmpty(user.PasswordHash),
            GoogleEmail = googleEmail,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }
}
