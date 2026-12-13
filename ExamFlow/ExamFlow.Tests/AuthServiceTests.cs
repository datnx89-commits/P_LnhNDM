using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.Implement.Services;
using Microsoft.Extensions.Configuration;

namespace ExamFlow.Tests;

public class AuthServiceTests
{
    private readonly InMemoryUserRepo _userRepo = new();
    private readonly InMemorySessionRepo _sessionRepo = new();
    private readonly InMemoryTokenRepo _tokenRepo = new();
    private readonly InMemoryOauthRepo _oauthRepo = new();
    private readonly PasswordHasherService _passwordHasher = new();
    private readonly TokenService _tokenService;
    private readonly FakeGoogleValidator _googleValidator = new();
    private readonly FakeEmailSender _emailSender = new();
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "TEST_SECRET_KEY_FOR_EXAMFLOW_AT_LEAST_32_CHARS",
                ["Jwt:Issuer"] = "ExamFlow.API",
                ["Jwt:Audience"] = "ExamFlow.Client",
                ["Jwt:ExpireMinutes"] = "60",
                ["Jwt:RefreshTokenExpireDays"] = "7"
            })
            .Build();

        _tokenService = new TokenService(config);
        _authService = new AuthService(
            _userRepo,
            _sessionRepo,
            _tokenRepo,
            _oauthRepo,
            _passwordHasher,
            _tokenService,
            _googleValidator,
            _emailSender);
    }

    [Fact]
    public async Task Register_And_VerifyEmail_Activates_Account_And_Issues_Tokens()
    {
        await _authService.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Nguyen Van A",
            Email = "a@examflow.edu.vn",
            Password = "Password1",
            Role = "LECTURER"
        });

        Assert.False(string.IsNullOrWhiteSpace(_emailSender.LastSentOtp));

        AuthResponseDto auth = await _authService.VerifyEmailAsync(new VerifyEmailRequestDto
        {
            Email = "a@examflow.edu.vn",
            Otp = _emailSender.LastSentOtp!
        });

        Assert.Equal("ACTIVE", auth.User.Status);
        Assert.Equal("LECTURER", auth.User.Role);
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(auth.RefreshToken));
    }

    [Fact]
    public async Task Register_DuplicateEmail_Throws_409_BR01()
    {
        await _authService.RegisterAsync(new RegisterRequestDto
        {
            FullName = "User One",
            Email = "dup@examflow.edu.vn",
            Password = "Password1",
            Role = "STUDENT"
        });

        AppException ex = await Assert.ThrowsAsync<AppException>(() =>
            _authService.RegisterAsync(new RegisterRequestDto
            {
                FullName = "User Two",
                Email = "DUP@examflow.edu.vn",
                Password = "Password1",
                Role = "STUDENT"
            }));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task Login_LockedAccount_Throws_403_BR04()
    {
        await _userRepo.AddAsync(new User
        {
            Id = 10,
            Email = "locked@examflow.edu.vn",
            FullName = "Locked User",
            PasswordHash = _passwordHasher.HashPassword("Password1"),
            Role = "STUDENT",
            Status = "LOCKED",
            TokenVersion = 1
        });

        AppException ex = await Assert.ThrowsAsync<AppException>(() =>
            _authService.LoginAsync(new LoginRequestDto
            {
                Email = "locked@examflow.edu.vn",
                Password = "Password1"
            }));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_GoogleOnlyAccount_Throws_400_BR05()
    {
        await _userRepo.AddAsync(new User
        {
            Id = 20,
            Email = "googleonly@gmail.com",
            FullName = "Google User",
            PasswordHash = null,
            Role = "STUDENT",
            Status = "ACTIVE",
            TokenVersion = 1
        });

        AppException ex = await Assert.ThrowsAsync<AppException>(() =>
            _authService.ForgotPasswordAsync(new ForgotPasswordRequestDto
            {
                Email = "googleonly@gmail.com"
            }));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task ResendOtp_Within60Seconds_Throws_429()
    {
        await _authService.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Spam User",
            Email = "spam@examflow.edu.vn",
            Password = "Password1",
            Role = "STUDENT"
        });

        AppException ex = await Assert.ThrowsAsync<AppException>(() =>
            _authService.ResendVerificationAsync(new ResendVerificationRequestDto
            {
                Email = "spam@examflow.edu.vn"
            }));

        Assert.Equal(429, ex.StatusCode);
    }

    private class InMemoryUserRepo : IUserRepository
    {
        private readonly List<User> _users = new();
        private long _nextId = 1;

        public Task<User?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.FirstOrDefault(u => u.Id == id));

        public Task<User?> GetByIdReadOnlyAsync(long id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.FirstOrDefault(u => u.Id == id));

        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.FirstOrDefault(u => u.Email == email));

        public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.Any(u => u.Email == email));

        public Task AddAsync(User user, CancellationToken cancellationToken = default)
        {
            if (user.Id == 0) user.Id = _nextId++;
            _users.Add(user);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private class InMemorySessionRepo : IUserSessionRepository
    {
        private readonly List<UserSession> _sessions = new();

        public Task<UserSession?> GetByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken = default) =>
            Task.FromResult(_sessions.FirstOrDefault(s => s.RefreshTokenHash == refreshTokenHash));

        public Task AddAsync(UserSession session, CancellationToken cancellationToken = default)
        {
            _sessions.Add(session);
            return Task.CompletedTask;
        }

        public Task RevokeAllByUserIdAsync(long userId, DateTime revokedAtUtc, CancellationToken cancellationToken = default)
        {
            foreach (UserSession s in _sessions.Where(s => s.UserId == userId && s.RevokedAt == null))
            {
                s.RevokedAt = revokedAtUtc;
            }
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private class InMemoryTokenRepo : IVerificationTokenRepository
    {
        private readonly List<VerificationToken> _tokens = new();

        public Task<VerificationToken?> GetLatestActiveAsync(long userId, string purpose, CancellationToken cancellationToken = default) =>
            Task.FromResult(_tokens.Where(t => t.UserId == userId && t.TokenPurpose == purpose && t.UsedAt == null)
                .OrderByDescending(t => t.CreatedAt).FirstOrDefault());

        public Task<VerificationToken?> GetValidTokenAsync(long userId, string purpose, string tokenHash, DateTime nowUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult(_tokens.FirstOrDefault(t =>
                t.UserId == userId && t.TokenPurpose == purpose && t.TokenHash == tokenHash && t.UsedAt == null && t.ExpiresAt > nowUtc));

        public Task AddAsync(VerificationToken token, CancellationToken cancellationToken = default)
        {
            _tokens.Add(token);
            return Task.CompletedTask;
        }

        public Task InvalidateUnusedAsync(long userId, string purpose, DateTime nowUtc, CancellationToken cancellationToken = default)
        {
            foreach (VerificationToken t in _tokens.Where(t => t.UserId == userId && t.TokenPurpose == purpose && t.UsedAt == null))
            {
                t.UsedAt = nowUtc;
            }
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private class InMemoryOauthRepo : IUserOauthAccountRepository
    {
        private readonly List<UserOauthAccount> _accounts = new();

        public Task<UserOauthAccount?> GetByProviderAsync(string provider, string providerUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_accounts.FirstOrDefault(a => a.Provider == provider && a.ProviderUserId == providerUserId));

        public Task<UserOauthAccount?> GetByUserIdAndProviderAsync(long userId, string provider, CancellationToken cancellationToken = default) =>
            Task.FromResult(_accounts.FirstOrDefault(a => a.UserId == userId && a.Provider == provider));

        public Task AddAsync(UserOauthAccount account, CancellationToken cancellationToken = default)
        {
            _accounts.Add(account);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private class FakeGoogleValidator : IGoogleTokenValidator
    {
        public Task<GoogleUserInfoDto> ValidateIdTokenAsync(string idToken, CancellationToken cancellationToken = default) =>
            Task.FromResult(new GoogleUserInfoDto
            {
                ProviderUserId = "google-uid-1",
                Email = "google@gmail.com",
                FullName = "Google Tester"
            });
    }

    private class FakeEmailSender : IEmailSenderService
    {
        public string? LastSentOtp { get; private set; }

        public Task SendOtpEmailAsync(string toEmail, string subject, string otp, string purposeText, CancellationToken cancellationToken = default)
        {
            LastSentOtp = otp;
            return Task.CompletedTask;
        }
    }
}
