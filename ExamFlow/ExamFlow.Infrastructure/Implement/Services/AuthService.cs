using System.Security.Cryptography;
using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Application.Exceptions;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace ExamFlow.Infrastructure.Implement.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IUserOauthAccountRepository _userOauthAccountRepository;
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IVerificationTokenRepository _verificationTokenRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IGoogleTokenValidator _googleTokenValidator;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IUserOauthAccountRepository userOauthAccountRepository,
        IUserSessionRepository userSessionRepository,
        IVerificationTokenRepository verificationTokenRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService,
        IGoogleTokenValidator googleTokenValidator,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _userOauthAccountRepository = userOauthAccountRepository;
        _userSessionRepository = userSessionRepository;
        _verificationTokenRepository = verificationTokenRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _googleTokenValidator = googleTokenValidator;
        _logger = logger;
    }

    public async Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var fullName = request.FullName.Trim();
        var role = request.Role.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(fullName))
            throw new BadRequestException("Họ và tên không được để trống.");

        if (role is not ("STUDENT" or "LECTURER"))
            throw new BadRequestException("Vai trò đăng ký không hợp lệ.");

        ValidatePasswordStrength(request.Password);

        if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
            throw new BadRequestException("Mật khẩu xác nhận không khớp.");

        if (await _userRepository.ExistsByEmailAsync(email, cancellationToken))
            throw new ConflictException("Email này đã được đăng ký trên hệ thống.");

        var now = DateTime.UtcNow;
        var user = new User
        {
            Email = email,
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            FullName = fullName,
            Role = role,
            Status = "PENDING_EMAIL",
            TokenVersion = 1,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        var otp = GenerateNumericOtp();
        await _verificationTokenRepository.AddAsync(new VerificationToken
        {
            UserId = user.Id,
            TokenPurpose = "EMAIL_VERIFY",
            TokenHash = _jwtTokenService.HashToken(otp),
            ExpiresAt = now.AddMinutes(30),
            CreatedAt = now
        }, cancellationToken);
        await _verificationTokenRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("[ExamFlow Auth] Email verification OTP for {Email}: {Otp}", email, otp);

        return new RegisterResponseDto
        {
            UserId = user.Id,
            Email = user.Email,
            Role = user.Role,
            Status = user.Status,
            Message = "Đăng ký thành công. Vui lòng kiểm tra email để xác thực tài khoản."
        };
    }

    public async Task<AuthResponseDto> VerifyEmailAsync(VerifyEmailRequestDto request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy tài khoản tương ứng với email này.");

        if (user.Status == "LOCKED")
            throw new ForbiddenException("Tài khoản của bạn đang bị khóa bởi quản trị viên.");

        if (user.Status == "ACTIVE")
            throw new BadRequestException("Tài khoản đã được xác thực trước đó.");

        var tokenRecord = await _verificationTokenRepository.GetLatestActiveByUserAndPurposeAsync(user.Id, "EMAIL_VERIFY", cancellationToken);
        var now = DateTime.UtcNow;

        if (tokenRecord is null || tokenRecord.ExpiresAt <= now)
            throw new BadRequestException("Mã xác thực không hợp lệ hoặc đã hết hạn.");

        if (!string.Equals(tokenRecord.TokenHash, _jwtTokenService.HashToken(request.Token.Trim()), StringComparison.Ordinal))
            throw new BadRequestException("Mã xác thực không hợp lệ hoặc đã hết hạn.");

        tokenRecord.UsedAt = now;
        user.Status = "ACTIVE";
        user.EmailVerifiedAt = now;
        user.UpdatedAt = now;

        return await IssueSessionTokensAsync(user, cancellationToken);
    }

    public async Task<MessageResponseDto> ResendVerificationAsync(ResendVerificationRequestDto request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy tài khoản tương ứng với email này.");

        if (user.Status == "ACTIVE")
            throw new BadRequestException("Tài khoản này đã được kích hoạt trước đó.");

        if (user.Status == "LOCKED")
            throw new ForbiddenException("Tài khoản của bạn đang bị khóa bởi quản trị viên.");

        var now = DateTime.UtcNow;
        var latest = await _verificationTokenRepository.GetLatestActiveByUserAndPurposeAsync(user.Id, "EMAIL_VERIFY", cancellationToken);
        if (latest is not null && latest.CreatedAt.AddSeconds(60) > now)
            throw new TooManyRequestsException("Vui lòng chờ trước khi yêu cầu gửi lại mã xác thực.");

        await _verificationTokenRepository.InvalidatePendingTokensAsync(user.Id, "EMAIL_VERIFY", now, cancellationToken);

        var otp = GenerateNumericOtp();
        await _verificationTokenRepository.AddAsync(new VerificationToken
        {
            UserId = user.Id,
            TokenPurpose = "EMAIL_VERIFY",
            TokenHash = _jwtTokenService.HashToken(otp),
            ExpiresAt = now.AddMinutes(30),
            CreatedAt = now
        }, cancellationToken);
        await _verificationTokenRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("[ExamFlow Auth] Resent email verification OTP for {Email}: {Otp}", email, otp);

        return new MessageResponseDto
        {
            Message = "Đã gửi lại mã xác thực tới email của bạn."
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(request.Password))
            throw new BadRequestException("Vui lòng nhập đầy đủ email và mật khẩu.");

        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null)
            throw new UnauthorizedException("Email hoặc mật khẩu không chính xác.");

        if (string.IsNullOrEmpty(user.PasswordHash))
            throw new BadRequestException("Tài khoản này chỉ liên kết Google. Vui lòng tiếp tục với Google.");

        if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Email hoặc mật khẩu không chính xác.");

        if (user.Status == "LOCKED")
            throw new ForbiddenException("Tài khoản của bạn đang bị khóa bởi quản trị viên.");

        if (user.Status == "PENDING_EMAIL")
            throw new ForbiddenException("Tài khoản chưa xác thực email. Vui lòng xác thực trước khi đăng nhập.");

        return await IssueSessionTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new BadRequestException("Thiếu refresh token.");

        var hash = _jwtTokenService.HashToken(refreshToken.Trim());
        var session = await _userSessionRepository.GetByRefreshTokenHashAsync(hash, cancellationToken);
        var now = DateTime.UtcNow;

        if (session is null || session.RevokedAt is not null || session.ExpiresAt <= now)
            throw new UnauthorizedException("Phiên đăng nhập không hợp lệ, đã hết hạn hoặc đã bị thu hồi.");

        var user = session.User ?? await _userRepository.GetByIdAsync(session.UserId, cancellationToken);
        if (user is null)
            throw new UnauthorizedException("Phiên đăng nhập không hợp lệ, đã hết hạn hoặc đã bị thu hồi.");

        if (user.Status == "LOCKED")
            throw new ForbiddenException("Tài khoản của bạn đang bị khóa bởi quản trị viên.");

        if (user.Status != "ACTIVE")
            throw new ForbiddenException("Tài khoản chưa được kích hoạt.");

        // Rotate refresh token: revoke old session and issue a new session
        session.RevokedAt = now;

        return await IssueSessionTokensAsync(user, cancellationToken);
    }

    public async Task LogoutAsync(string? refreshToken, long? userId = null, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var hash = _jwtTokenService.HashToken(refreshToken.Trim());
            var session = await _userSessionRepository.GetByRefreshTokenHashAsync(hash, cancellationToken);
            if (session is not null && session.RevokedAt is null)
            {
                session.RevokedAt = now;
                await _userSessionRepository.SaveChangesAsync(cancellationToken);
            }
            return;
        }

        if (userId.HasValue)
        {
            await _userSessionRepository.RevokeAllByUserIdAsync(userId.Value, now, cancellationToken);
            await _userSessionRepository.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<MessageResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);

        if (user is not null)
        {
            if (string.IsNullOrEmpty(user.PasswordHash))
                throw new BadRequestException("Tài khoản chỉ đăng nhập bằng Google không hỗ trợ đặt lại mật khẩu truyền thống.");

            if (user.Status == "LOCKED")
                throw new ForbiddenException("Tài khoản của bạn đang bị khóa bởi quản trị viên.");

            var now = DateTime.UtcNow;
            await _verificationTokenRepository.InvalidatePendingTokensAsync(user.Id, "PASSWORD_RESET", now, cancellationToken);

            var otp = GenerateNumericOtp();
            await _verificationTokenRepository.AddAsync(new VerificationToken
            {
                UserId = user.Id,
                TokenPurpose = "PASSWORD_RESET",
                TokenHash = _jwtTokenService.HashToken(otp),
                ExpiresAt = now.AddMinutes(15), // BR-05: max 15 minutes
                CreatedAt = now
            }, cancellationToken);
            await _verificationTokenRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("[ExamFlow Auth] Password reset OTP for {Email}: {Otp}", email, otp);
        }

        return new MessageResponseDto
        {
            Message = "Nếu email tồn tại trên hệ thống, liên kết đặt lại mật khẩu có hiệu lực 15 phút đã được gửi."
        };
    }

    public async Task<MessageResponseDto> ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy tài khoản tương ứng.");

        if (string.IsNullOrEmpty(user.PasswordHash))
            throw new BadRequestException("Tài khoản chỉ đăng nhập bằng Google không hỗ trợ đặt lại mật khẩu truyền thống.");

        ValidatePasswordStrength(request.NewPassword);

        if (!string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
            throw new BadRequestException("Mật khẩu xác nhận không khớp.");

        var now = DateTime.UtcNow;
        var tokenRecord = await _verificationTokenRepository.GetLatestActiveByUserAndPurposeAsync(user.Id, "PASSWORD_RESET", cancellationToken);
        if (tokenRecord is null || tokenRecord.ExpiresAt <= now ||
            !string.Equals(tokenRecord.TokenHash, _jwtTokenService.HashToken(request.Token.Trim()), StringComparison.Ordinal))
        {
            throw new BadRequestException("Liên kết hoặc mã khôi phục không hợp lệ, đã hết hạn (quá 15 phút) hoặc đã được sử dụng.");
        }

        tokenRecord.UsedAt = now;
        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        user.TokenVersion += 1; // BR-04: revoke all existing JWT tokens
        user.UpdatedAt = now;

        await _userSessionRepository.RevokeAllByUserIdAsync(user.Id, now, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return new MessageResponseDto
        {
            Message = "Đặt lại mật khẩu thành công. Vui lòng đăng nhập lại."
        };
    }

    public async Task<GoogleLoginResponseDto> GoogleLoginAsync(GoogleLoginRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.IdToken))
            throw new BadRequestException("Thiếu mã xác thực Google.");

        var profile = await _googleTokenValidator.ValidateIdTokenAsync(request.IdToken.Trim(), cancellationToken);
        var now = DateTime.UtcNow;

        // 1. Existing Google OAuth link (matched by provider + Google 'sub')
        var oauthAccount = await _userOauthAccountRepository.GetByProviderAsync("GOOGLE", profile.ProviderUserId, cancellationToken);
        if (oauthAccount is not null)
        {
            var linkedUser = oauthAccount.User ?? await _userRepository.GetByIdAsync(oauthAccount.UserId, cancellationToken);
            if (linkedUser is null)
                throw new UnauthorizedException("Token Google không hợp lệ hoặc đã hết hạn.");

            if (linkedUser.Status == "LOCKED")
                throw new ForbiddenException("Tài khoản của bạn đang bị khóa bởi quản trị viên.");

            if (linkedUser.Status == "PENDING_EMAIL")
            {
                linkedUser.Status = "ACTIVE";
                linkedUser.EmailVerifiedAt ??= now;
                linkedUser.UpdatedAt = now;
                await _verificationTokenRepository.InvalidatePendingTokensAsync(linkedUser.Id, "EMAIL_VERIFY", now, cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(linkedUser.AvatarUrl) && !string.IsNullOrWhiteSpace(profile.AvatarUrl))
            {
                linkedUser.AvatarUrl = profile.AvatarUrl;
                linkedUser.UpdatedAt = now;
            }

            if (!string.Equals(oauthAccount.ProviderEmail, profile.Email, StringComparison.OrdinalIgnoreCase))
            {
                oauthAccount.ProviderEmail = profile.Email;
            }

            var auth = await IssueSessionTokensAsync(linkedUser, cancellationToken);
            return MapToGoogleAuthResponse(auth);
        }

        // 2. Auto-link by verified Google email if an account already exists (BR-01)
        var existingUser = await _userRepository.GetByEmailAsync(profile.Email, cancellationToken);
        if (existingUser is not null)
        {
            if (existingUser.Status == "LOCKED")
                throw new ForbiddenException("Tài khoản của bạn đang bị khóa bởi quản trị viên.");

            var existingProviderLink = await _userOauthAccountRepository.GetByUserAndProviderAsync(existingUser.Id, "GOOGLE", cancellationToken);
            if (existingProviderLink is not null && !string.Equals(existingProviderLink.ProviderUserId, profile.ProviderUserId, StringComparison.Ordinal))
                throw new ConflictException("Email này đã được liên kết với một tài khoản Google khác.");

            if (existingUser.Status == "PENDING_EMAIL")
            {
                existingUser.Status = "ACTIVE";
                existingUser.EmailVerifiedAt ??= now;
                existingUser.UpdatedAt = now;
                await _verificationTokenRepository.InvalidatePendingTokensAsync(existingUser.Id, "EMAIL_VERIFY", now, cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(existingUser.AvatarUrl) && !string.IsNullOrWhiteSpace(profile.AvatarUrl))
            {
                existingUser.AvatarUrl = profile.AvatarUrl;
                existingUser.UpdatedAt = now;
            }

            if (existingProviderLink is null)
            {
                await _userOauthAccountRepository.AddAsync(new UserOauthAccount
                {
                    UserId = existingUser.Id,
                    Provider = "GOOGLE",
                    ProviderUserId = profile.ProviderUserId,
                    ProviderEmail = profile.Email,
                    CreatedAt = now
                }, cancellationToken);
            }

            var auth = await IssueSessionTokensAsync(existingUser, cancellationToken);
            return MapToGoogleAuthResponse(auth);
        }

        // 3. First-time Google user: issue signed onboarding token for G-05 Role Selection (BR-02)
        var onboardingToken = _jwtTokenService.GenerateGoogleOnboardingToken(profile);
        return new GoogleLoginResponseDto
        {
            RequiresRoleSelection = true,
            OnboardingToken = onboardingToken,
            GoogleProfile = new GoogleProfileDto
            {
                Email = profile.Email,
                FullName = profile.FullName,
                AvatarUrl = profile.AvatarUrl
            }
        };
    }

    public async Task<AuthResponseDto> SelectRoleAsync(SelectRoleRequestDto request, CancellationToken cancellationToken = default)
    {
        var profile = _jwtTokenService.ValidateGoogleOnboardingToken(request.OnboardingToken);
        var role = request.Role?.Trim().ToUpperInvariant();

        if (role is not ("STUDENT" or "LECTURER"))
            throw new BadRequestException("Vai trò được chọn chỉ có thể là Sinh viên hoặc Giảng viên.");

        var existingOauth = await _userOauthAccountRepository.GetByProviderAsync("GOOGLE", profile.ProviderUserId, cancellationToken);
        if (existingOauth is not null || await _userRepository.ExistsByEmailAsync(profile.Email, cancellationToken))
            throw new ConflictException("Tài khoản Google này đã được đăng ký trước đó. Vui lòng đăng nhập lại.");

        var now = DateTime.UtcNow;
        var user = new User
        {
            Email = profile.Email,
            PasswordHash = null,
            FullName = profile.FullName,
            AvatarUrl = profile.AvatarUrl,
            Role = role,
            Status = "ACTIVE",
            TokenVersion = 1,
            EmailVerifiedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        await _userOauthAccountRepository.AddAsync(new UserOauthAccount
        {
            UserId = user.Id,
            Provider = "GOOGLE",
            ProviderUserId = profile.ProviderUserId,
            ProviderEmail = profile.Email,
            CreatedAt = now
        }, cancellationToken);

        return await IssueSessionTokensAsync(user, cancellationToken);
    }

    private static GoogleLoginResponseDto MapToGoogleAuthResponse(AuthResponseDto auth) => new()
    {
        RequiresRoleSelection = false,
        AccessToken = auth.AccessToken,
        RefreshToken = auth.RefreshToken,
        ExpiresAt = auth.ExpiresAt,
        RefreshExpiresAt = auth.RefreshExpiresAt,
        User = auth.User
    };

    private async Task<AuthResponseDto> IssueSessionTokensAsync(User user, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var (accessToken, accessExpiresAt) = _jwtTokenService.GenerateAccessToken(
            user.Id,
            user.Email,
            user.FullName,
            user.Role,
            user.TokenVersion);

        var rawRefreshToken = _jwtTokenService.GenerateRefreshToken();
        var refreshExpiresAt = now.AddDays(_jwtTokenService.RefreshTokenExpireDays);

        await _userSessionRepository.AddAsync(new UserSession
        {
            UserId = user.Id,
            RefreshTokenHash = _jwtTokenService.HashToken(rawRefreshToken),
            ExpiresAt = refreshExpiresAt,
            CreatedAt = now
        }, cancellationToken);

        await _userSessionRepository.SaveChangesAsync(cancellationToken);

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = rawRefreshToken,
            ExpiresAt = accessExpiresAt,
            RefreshExpiresAt = refreshExpiresAt,
            User = new AuthUserDto
            {
                Id = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                AvatarUrl = user.AvatarUrl,
                Role = user.Role,
                Status = user.Status
            }
        };
    }

    private static void ValidatePasswordStrength(string password)
    {
        if (string.IsNullOrWhiteSpace(password) ||
            password.Length < 8 ||
            !password.Any(char.IsUpper) ||
            !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit))
        {
            throw new BadRequestException("Mật khẩu phải có ít nhất 8 ký tự, gồm chữ hoa, chữ thường và số.");
        }
    }

    private static string GenerateNumericOtp() =>
        RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString();
}
