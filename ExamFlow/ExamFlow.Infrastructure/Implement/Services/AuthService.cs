using System.Text.RegularExpressions;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class AuthService : IAuthService
{
    private const string PurposeEmailVerify = "EMAIL_VERIFY";
    private const string PurposePasswordReset = "PASSWORD_RESET";
    private const string ProviderGoogle = "GOOGLE";

    private readonly IUserRepository _userRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IVerificationTokenRepository _tokenRepository;
    private readonly IUserOauthAccountRepository _oauthRepository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IGoogleTokenValidator _googleValidator;
    private readonly IEmailSenderService _emailSender;

    public AuthService(
        IUserRepository userRepository,
        IUserSessionRepository sessionRepository,
        IVerificationTokenRepository tokenRepository,
        IUserOauthAccountRepository oauthRepository,
        IPasswordHasherService passwordHasher,
        ITokenService tokenService,
        IGoogleTokenValidator googleValidator,
        IEmailSenderService emailSender)
    {
        _userRepository = userRepository;
        _sessionRepository = sessionRepository;
        _tokenRepository = tokenRepository;
        _oauthRepository = oauthRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _googleValidator = googleValidator;
        _emailSender = emailSender;
    }

    public async Task<MessageResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        string fullName = request.FullName.Trim();
        string email = NormalizeEmail(request.Email);
        string role = NormalizeRegistrableRole(request.Role);

        if (fullName.Length < 2)
        {
            throw new AppException(400, "Họ và tên cần có tối thiểu 2 ký tự.");
        }

        ValidateEmailFormat(email);
        ValidatePasswordStrength(request.Password);

        // BR-01: Mỗi email chỉ được đăng ký tối đa 1 tài khoản.
        if (await _userRepository.EmailExistsAsync(email, cancellationToken))
        {
            throw new AppException(409, "Email này đã được đăng ký trên hệ thống.");
        }

        DateTime nowUtc = DateTime.UtcNow;
        var user = new User
        {
            Email = email,
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            FullName = fullName,
            Role = role,
            Status = "PENDING_EMAIL",
            TokenVersion = 1,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        };

        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        await CreateAndSendOtpAsync(
            user.Id,
            user.Email,
            PurposeEmailVerify,
            "ExamFlow — Mã xác thực Email",
            "xác thực email",
            cancellationToken);

        return new MessageResponseDto
        {
            Message = "Đăng ký thành công. Vui lòng kiểm tra email để lấy mã OTP kích hoạt tài khoản."
        };
    }

    public async Task<AuthResponseDto> VerifyEmailAsync(VerifyEmailRequestDto request, CancellationToken cancellationToken = default)
    {
        string email = NormalizeEmail(request.Email);
        string otp = request.Otp.Trim();

        User? user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null)
        {
            throw new AppException(404, "Không tìm thấy tài khoản với email này.");
        }

        if (user.Status == "LOCKED")
        {
            throw new AppException(403, "Tài khoản đang bị khóa bởi Quản trị viên.");
        }

        DateTime nowUtc = DateTime.UtcNow;
        string otpHash = _tokenService.HashValue(otp);

        VerificationToken? token = await _tokenRepository.GetValidTokenAsync(
            user.Id,
            PurposeEmailVerify,
            otpHash,
            nowUtc,
            cancellationToken);

        if (token is null)
        {
            throw new AppException(400, "Mã OTP không hợp lệ hoặc đã hết hạn.");
        }

        // BR-02: Kích hoạt ngay sau khi xác thực email thành công (cả STUDENT và LECTURER).
        token.UsedAt = nowUtc;
        user.Status = "ACTIVE";
        user.EmailVerifiedAt = nowUtc;
        user.UpdatedAt = nowUtc;

        await _tokenRepository.SaveChangesAsync(cancellationToken);
        return await IssueAuthResponseAsync(user, cancellationToken);
    }

    public async Task<MessageResponseDto> ResendVerificationAsync(ResendVerificationRequestDto request, CancellationToken cancellationToken = default)
    {
        string email = NormalizeEmail(request.Email);
        User? user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null)
        {
            throw new AppException(404, "Không tìm thấy tài khoản với email này.");
        }

        if (user.Status == "ACTIVE")
        {
            throw new AppException(400, "Tài khoản này đã xác thực email rồi.");
        }

        if (user.Status == "LOCKED")
        {
            throw new AppException(403, "Tài khoản đang bị khóa.");
        }

        await CreateAndSendOtpAsync(
            user.Id,
            user.Email,
            PurposeEmailVerify,
            "ExamFlow — Gửi lại mã xác thực Email",
            "xác thực email",
            cancellationToken);

        return new MessageResponseDto
        {
            Message = "Đã gửi lại mã OTP xác thực về email của bạn."
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        string email = NormalizeEmail(request.Email);
        ValidateEmailFormat(email);

        User? user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null)
        {
            throw new AppException(401, "Email hoặc mật khẩu không chính xác.");
        }

        if (string.IsNullOrEmpty(user.PasswordHash))
        {
            throw new AppException(400, "Tài khoản này đăng nhập bằng Google. Vui lòng bấm 'Tiếp tục với Google'.");
        }

        if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            throw new AppException(401, "Email hoặc mật khẩu không chính xác.");
        }

        EnsureUserCanLogin(user);
        return await IssueAuthResponseAsync(user, cancellationToken);
    }

    public async Task<GoogleLoginResponseDto> GoogleLoginAsync(GoogleLoginRequestDto request, CancellationToken cancellationToken = default)
    {
        GoogleUserInfoDto googleUser = await _googleValidator.ValidateIdTokenAsync(request.IdToken, cancellationToken);

        // 1. Đã liên kết Google từ trước.
        UserOauthAccount? existingOauth = await _oauthRepository.GetByProviderAsync(
            ProviderGoogle,
            googleUser.ProviderUserId,
            cancellationToken);

        if (existingOauth is not null)
        {
            EnsureUserCanLogin(existingOauth.User);
            AuthResponseDto auth = await IssueAuthResponseAsync(existingOauth.User, cancellationToken);
            return MapToGoogleLoggedInResponse(auth);
        }

        // 2. BR-01: Email đã tồn tại bằng mật khẩu → tự động liên kết tài khoản Google.
        User? existingUser = await _userRepository.GetByEmailAsync(googleUser.Email, cancellationToken);
        if (existingUser is not null)
        {
            if (existingUser.Status == "LOCKED")
            {
                throw new AppException(403, "Tài khoản của bạn đang bị khóa bởi Quản trị viên.");
            }

            DateTime nowUtc = DateTime.UtcNow;
            if (existingUser.Status == "PENDING_EMAIL")
            {
                existingUser.Status = "ACTIVE";
                existingUser.EmailVerifiedAt = nowUtc;
                existingUser.UpdatedAt = nowUtc;
            }

            if (string.IsNullOrWhiteSpace(existingUser.AvatarUrl) && !string.IsNullOrWhiteSpace(googleUser.AvatarUrl))
            {
                existingUser.AvatarUrl = googleUser.AvatarUrl;
                existingUser.UpdatedAt = nowUtc;
            }

            await _oauthRepository.AddAsync(new UserOauthAccount
            {
                UserId = existingUser.Id,
                Provider = ProviderGoogle,
                ProviderUserId = googleUser.ProviderUserId,
                ProviderEmail = googleUser.Email,
                CreatedAt = nowUtc
            }, cancellationToken);
            await _oauthRepository.SaveChangesAsync(cancellationToken);

            AuthResponseDto auth = await IssueAuthResponseAsync(existingUser, cancellationToken);
            return MapToGoogleLoggedInResponse(auth);
        }

        // 3. Lần đầu đăng nhập Google → yêu cầu chọn vai trò (UC05).
        return new GoogleLoginResponseDto
        {
            RequiresRoleSelection = true,
            OnboardingToken = _tokenService.CreateOnboardingToken(googleUser)
        };
    }

    public async Task<AuthResponseDto> CompleteGoogleRoleAsync(CompleteGoogleRoleRequestDto request, CancellationToken cancellationToken = default)
    {
        OnboardingTokenPayloadDto? payload = _tokenService.ValidateOnboardingToken(request.OnboardingToken);
        if (payload is null)
        {
            throw new AppException(401, "Phiên chọn vai trò đã hết hạn. Vui lòng đăng nhập lại với Google.");
        }

        string role = NormalizeRegistrableRole(request.Role);

        if (await _userRepository.EmailExistsAsync(payload.Email, cancellationToken))
        {
            throw new AppException(409, "Tài khoản với email này đã tồn tại. Vui lòng đăng nhập lại.");
        }

        // BR-02: Tài khoản Google lần đầu được kích hoạt ACTIVE ngay sau khi chọn vai trò.
        DateTime nowUtc = DateTime.UtcNow;
        var user = new User
        {
            Email = payload.Email,
            PasswordHash = null,
            FullName = payload.FullName,
            AvatarUrl = payload.AvatarUrl,
            Role = role,
            Status = "ACTIVE",
            TokenVersion = 1,
            EmailVerifiedAt = nowUtc,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        };

        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        await _oauthRepository.AddAsync(new UserOauthAccount
        {
            UserId = user.Id,
            Provider = ProviderGoogle,
            ProviderUserId = payload.ProviderUserId,
            ProviderEmail = payload.Email,
            CreatedAt = nowUtc
        }, cancellationToken);
        await _oauthRepository.SaveChangesAsync(cancellationToken);

        return await IssueAuthResponseAsync(user, cancellationToken);
    }

    public async Task<AuthResponseDto> RefreshAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new AppException(401, "Thiếu refresh token.");
        }

        string tokenHash = _tokenService.HashValue(request.RefreshToken.Trim());
        UserSession? session = await _sessionRepository.GetByRefreshTokenHashAsync(tokenHash, cancellationToken);

        DateTime nowUtc = DateTime.UtcNow;
        if (session is null || session.RevokedAt is not null || session.ExpiresAt <= nowUtc)
        {
            throw new AppException(401, "Phiên đăng nhập không hợp lệ hoặc đã hết hạn.");
        }

        EnsureUserCanLogin(session.User);

        // Rotate refresh token: thu hồi phiên cũ và tạo phiên mới.
        session.RevokedAt = nowUtc;
        await _sessionRepository.SaveChangesAsync(cancellationToken);

        return await IssueAuthResponseAsync(session.User, cancellationToken);
    }

    public async Task LogoutAsync(long userId, LogoutRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return;
        }

        string tokenHash = _tokenService.HashValue(request.RefreshToken.Trim());
        UserSession? session = await _sessionRepository.GetByRefreshTokenHashAsync(tokenHash, cancellationToken);

        if (session is not null && session.UserId == userId && session.RevokedAt is null)
        {
            session.RevokedAt = DateTime.UtcNow;
            await _sessionRepository.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<MessageResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        string email = NormalizeEmail(request.Email);
        ValidateEmailFormat(email);

        User? user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null)
        {
            throw new AppException(404, "Không tìm thấy tài khoản với email này.");
        }

        if (user.Status == "LOCKED")
        {
            throw new AppException(403, "Tài khoản đang bị khóa bởi Quản trị viên.");
        }

        // BR-05: Không áp dụng quên mật khẩu cho tài khoản chỉ liên kết Google.
        if (string.IsNullOrEmpty(user.PasswordHash))
        {
            throw new AppException(400, "Tài khoản này đăng nhập bằng Google, không sử dụng mật khẩu.");
        }

        await CreateAndSendOtpAsync(
            user.Id,
            user.Email,
            PurposePasswordReset,
            "ExamFlow — Mã OTP đặt lại mật khẩu",
            "đặt lại mật khẩu",
            cancellationToken);

        return new MessageResponseDto
        {
            Message = "Đã gửi mã OTP đặt lại mật khẩu về email (hiệu lực 15 phút)."
        };
    }

    public async Task<MessageResponseDto> ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        string email = NormalizeEmail(request.Email);
        string otp = request.Otp.Trim();

        ValidatePasswordStrength(request.NewPassword);

        User? user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null || string.IsNullOrEmpty(user.PasswordHash))
        {
            throw new AppException(400, "Yêu cầu đặt lại mật khẩu không hợp lệ.");
        }

        DateTime nowUtc = DateTime.UtcNow;
        string otpHash = _tokenService.HashValue(otp);

        // BR-05: OTP chỉ có hiệu lực 15 phút và dùng 1 lần duy nhất.
        VerificationToken? token = await _tokenRepository.GetValidTokenAsync(
            user.Id,
            PurposePasswordReset,
            otpHash,
            nowUtc,
            cancellationToken);

        if (token is null)
        {
            throw new AppException(400, "Mã OTP không hợp lệ hoặc đã hết hạn.");
        }

        token.UsedAt = nowUtc;
        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        user.TokenVersion += 1;
        user.UpdatedAt = nowUtc;

        await _sessionRepository.RevokeAllByUserIdAsync(user.Id, nowUtc, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return new MessageResponseDto
        {
            Message = "Đặt lại mật khẩu thành công. Vui lòng đăng nhập lại."
        };
    }

    private async Task CreateAndSendOtpAsync(
        long userId,
        string email,
        string purpose,
        string subject,
        string purposeText,
        CancellationToken cancellationToken)
    {
        DateTime nowUtc = DateTime.UtcNow;

        // Chống spam: mỗi lần gửi OTP cách nhau tối thiểu 60 giây (áp dụng chung cho cả xác thực email và quên mật khẩu).
        VerificationToken? latest = await _tokenRepository.GetLatestActiveAsync(userId, purpose, cancellationToken);
        if (latest is not null)
        {
            double elapsedSeconds = (nowUtc - latest.CreatedAt).TotalSeconds;
            if (elapsedSeconds < 60)
            {
                int remaining = (int)Math.Ceiling(60 - elapsedSeconds);
                throw new AppException(429, $"Vui lòng đợi {remaining} giây trước khi yêu cầu gửi lại mã OTP.");
            }
        }

        await _tokenRepository.InvalidateUnusedAsync(userId, purpose, nowUtc, cancellationToken);

        string otp = _tokenService.GenerateSixDigitOtp();
        await _tokenRepository.AddAsync(new VerificationToken
        {
            UserId = userId,
            TokenPurpose = purpose,
            TokenHash = _tokenService.HashValue(otp),
            ExpiresAt = nowUtc.AddMinutes(15),
            CreatedAt = nowUtc
        }, cancellationToken);
        await _tokenRepository.SaveChangesAsync(cancellationToken);

        await _emailSender.SendOtpEmailAsync(email, subject, otp, purposeText, cancellationToken);
    }

    private async Task<AuthResponseDto> IssueAuthResponseAsync(User user, CancellationToken cancellationToken)
    {
        string accessToken = _tokenService.CreateAccessToken(user);
        string refreshToken = _tokenService.CreateRefreshToken();
        DateTime nowUtc = DateTime.UtcNow;

        await _sessionRepository.AddAsync(new UserSession
        {
            UserId = user.Id,
            RefreshTokenHash = _tokenService.HashValue(refreshToken),
            ExpiresAt = nowUtc.AddDays(_tokenService.GetRefreshTokenExpireDays()),
            CreatedAt = nowUtc
        }, cancellationToken);
        await _sessionRepository.SaveChangesAsync(cancellationToken);

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            User = MapToAuthUserDto(user)
        };
    }

    private static GoogleLoginResponseDto MapToGoogleLoggedInResponse(AuthResponseDto auth)
    {
        return new GoogleLoginResponseDto
        {
            RequiresRoleSelection = false,
            AccessToken = auth.AccessToken,
            RefreshToken = auth.RefreshToken,
            User = auth.User
        };
    }

    private static AuthUserDto MapToAuthUserDto(User user)
    {
        return new AuthUserDto
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Role = user.Role,
            Status = user.Status,
            AvatarUrl = user.AvatarUrl,
            Phone = user.Phone
        };
    }

    private static void EnsureUserCanLogin(User user)
    {
        // BR-04: Chặn đăng nhập nếu tài khoản bị khóa hoặc chưa xác thực email.
        if (user.Status == "LOCKED")
        {
            throw new AppException(403, "Tài khoản của bạn đang bị khóa bởi Quản trị viên.");
        }

        if (user.Status == "PENDING_EMAIL")
        {
            throw new AppException(403, "Tài khoản chưa xác thực email. Vui lòng nhập mã OTP để kích hoạt.");
        }

        if (user.Status != "ACTIVE")
        {
            throw new AppException(403, "Tài khoản hiện không thể đăng nhập.");
        }
    }

    private static string NormalizeEmail(string email)
    {
        return (email ?? string.Empty).Trim().ToLowerInvariant();
    }

    private static string NormalizeRegistrableRole(string role)
    {
        string normalized = (role ?? string.Empty).Trim().ToUpperInvariant();
        if (normalized != "STUDENT" && normalized != "LECTURER")
        {
            throw new AppException(400, "Vai trò đăng ký chỉ được phép là STUDENT hoặc LECTURER.");
        }

        return normalized;
    }

    private static void ValidateEmailFormat(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
        {
            throw new AppException(400, "Địa chỉ email không đúng định dạng.");
        }
    }

    private static void ValidatePasswordStrength(string password)
    {
        if (string.IsNullOrEmpty(password)
            || password.Length < 8
            || !password.Any(char.IsUpper)
            || !password.Any(char.IsLower)
            || !password.Any(char.IsDigit))
        {
            throw new AppException(400, "Mật khẩu cần tối thiểu 8 ký tự, gồm chữ hoa, chữ thường và chữ số.");
        }
    }
}
