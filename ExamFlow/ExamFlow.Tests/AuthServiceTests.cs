using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Application.Exceptions;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.Implement.Services;
using ExamFlow.Tests.Fakes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace ExamFlow.Tests;

public class AuthServiceTests
{
    private static (
        AuthService Service,
        FakeUserRepository Users,
        FakeUserOauthAccountRepository OauthAccounts,
        FakeUserSessionRepository Sessions,
        FakeVerificationTokenRepository Tokens,
        FakeGoogleTokenValidator GoogleValidator,
        PasswordHasher Hasher,
        JwtTokenService Jwt) CreateSutWithGoogle()
    {
        var users = new FakeUserRepository();
        var oauthAccounts = new FakeUserOauthAccountRepository(users);
        var sessions = new FakeUserSessionRepository(users);
        var tokens = new FakeVerificationTokenRepository();
        var hasher = new PasswordHasher();
        var googleValidator = new FakeGoogleTokenValidator();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "TEST_SECRET_KEY_MUST_BE_AT_LEAST_32_CHARACTERS_LONG",
                ["Jwt:Issuer"] = "ExamFlow.API",
                ["Jwt:Audience"] = "ExamFlow.Client",
                ["Jwt:ExpireMinutes"] = "60",
                ["Jwt:RefreshTokenExpireDays"] = "7",
                ["GoogleAuth:ClientId"] = "test-google-client-id"
            })
            .Build();
        var jwt = new JwtTokenService(config);
        var service = new AuthService(
            users,
            oauthAccounts,
            sessions,
            tokens,
            hasher,
            jwt,
            googleValidator,
            NullLogger<AuthService>.Instance);
        return (service, users, oauthAccounts, sessions, tokens, googleValidator, hasher, jwt);
    }

    private static (AuthService Service, FakeUserRepository Users, FakeUserSessionRepository Sessions, FakeVerificationTokenRepository Tokens, PasswordHasher Hasher) CreateSut()
    {
        var (service, users, _, sessions, tokens, _, hasher, _) = CreateSutWithGoogle();
        return (service, users, sessions, tokens, hasher);
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsTokensAndPersistsHashedRefreshSession()
    {
        var (sut, users, sessions, _, hasher) = CreateSut();
        users.Items.Add(new User
        {
            Id = 1,
            Email = "tuan.nguyen@examflow.edu.vn",
            PasswordHash = hasher.HashPassword("ExamFlow@2026"),
            FullName = "TS. Nguyễn Minh Tuấn",
            Role = "LECTURER",
            Status = "ACTIVE",
            TokenVersion = 1
        });

        var res = await sut.LoginAsync(new LoginRequestDto
        {
            Email = "TUAN.NGUYEN@examflow.edu.vn",
            Password = "ExamFlow@2026"
        });

        Assert.False(string.IsNullOrWhiteSpace(res.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(res.RefreshToken));
        Assert.Equal("LECTURER", res.User.Role);
        Assert.Single(sessions.Items);
        Assert.NotEqual(res.RefreshToken, sessions.Items[0].RefreshTokenHash);
        Assert.Null(sessions.Items[0].RevokedAt);
    }

    [Fact]
    public async Task LoginAsync_InvalidPassword_ThrowsUnauthorizedWithPlainMessage()
    {
        var (sut, users, _, _, hasher) = CreateSut();
        users.Items.Add(new User
        {
            Id = 1,
            Email = "tuan@examflow.edu.vn",
            PasswordHash = hasher.HashPassword("ExamFlow@2026"),
            FullName = "Tuấn",
            Role = "LECTURER",
            Status = "ACTIVE",
            TokenVersion = 1
        });

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            sut.LoginAsync(new LoginRequestDto { Email = "tuan@examflow.edu.vn", Password = "WrongPassword1" }));

        Assert.Equal("Email hoặc mật khẩu không chính xác.", ex.Message);
    }

    [Fact]
    public async Task LoginAsync_LockedAccount_ThrowsForbidden()
    {
        var (sut, users, _, _, hasher) = CreateSut();
        users.Items.Add(new User
        {
            Id = 6,
            Email = "locked@examflow.edu.vn",
            PasswordHash = hasher.HashPassword("ExamFlow@2026"),
            FullName = "Locked User",
            Role = "STUDENT",
            Status = "LOCKED",
            TokenVersion = 2
        });

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            sut.LoginAsync(new LoginRequestDto { Email = "locked@examflow.edu.vn", Password = "ExamFlow@2026" }));

        Assert.Equal("Tài khoản của bạn đang bị khóa bởi quản trị viên.", ex.Message);
    }

    [Fact]
    public async Task LoginAsync_PendingEmailAccount_ThrowsForbidden()
    {
        var (sut, users, _, _, hasher) = CreateSut();
        users.Items.Add(new User
        {
            Id = 7,
            Email = "pending@examflow.edu.vn",
            PasswordHash = hasher.HashPassword("ExamFlow@2026"),
            FullName = "Pending User",
            Role = "STUDENT",
            Status = "PENDING_EMAIL",
            TokenVersion = 1
        });

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            sut.LoginAsync(new LoginRequestDto { Email = "pending@examflow.edu.vn", Password = "ExamFlow@2026" }));

        Assert.Equal("Tài khoản chưa xác thực email. Vui lòng xác thực trước khi đăng nhập.", ex.Message);
    }

    [Fact]
    public async Task LoginAsync_GoogleOnlyAccount_ThrowsBadRequest()
    {
        var (sut, users, _, _, _) = CreateSut();
        users.Items.Add(new User
        {
            Id = 2,
            Email = "oauth@examflow.edu.vn",
            PasswordHash = null,
            FullName = "Google User",
            Role = "LECTURER",
            Status = "ACTIVE",
            TokenVersion = 1
        });

        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            sut.LoginAsync(new LoginRequestDto { Email = "oauth@examflow.edu.vn", Password = "ExamFlow@2026" }));

        Assert.Contains("Google", ex.Message);
    }

    [Fact]
    public async Task RefreshTokenAsync_ValidSession_RotatesTokenAndRevokesOldSession()
    {
        var (sut, users, sessions, _, hasher) = CreateSut();
        users.Items.Add(new User
        {
            Id = 3,
            Email = "vy@examflow.edu.vn",
            PasswordHash = hasher.HashPassword("ExamFlow@2026"),
            FullName = "Thảo Vy",
            Role = "STUDENT",
            Status = "ACTIVE",
            TokenVersion = 1
        });

        var loginRes = await sut.LoginAsync(new LoginRequestDto { Email = "vy@examflow.edu.vn", Password = "ExamFlow@2026" });
        var firstSession = sessions.Items[0];

        var refreshRes = await sut.RefreshTokenAsync(loginRes.RefreshToken);

        Assert.NotNull(firstSession.RevokedAt);
        Assert.Equal(2, sessions.Items.Count);
        Assert.NotEqual(loginRes.RefreshToken, refreshRes.RefreshToken);
        Assert.False(string.IsNullOrWhiteSpace(refreshRes.AccessToken));

        await Assert.ThrowsAsync<UnauthorizedException>(() => sut.RefreshTokenAsync(loginRes.RefreshToken));
    }

    [Fact]
    public async Task LogoutAsync_RevokesSession()
    {
        var (sut, users, sessions, _, hasher) = CreateSut();
        users.Items.Add(new User
        {
            Id = 3,
            Email = "vy@examflow.edu.vn",
            PasswordHash = hasher.HashPassword("ExamFlow@2026"),
            FullName = "Thảo Vy",
            Role = "STUDENT",
            Status = "ACTIVE",
            TokenVersion = 1
        });

        var loginRes = await sut.LoginAsync(new LoginRequestDto { Email = "vy@examflow.edu.vn", Password = "ExamFlow@2026" });
        await sut.LogoutAsync(loginRes.RefreshToken, 3);

        Assert.NotNull(sessions.Items[0].RevokedAt);
        await Assert.ThrowsAsync<UnauthorizedException>(() => sut.RefreshTokenAsync(loginRes.RefreshToken));
    }

    [Fact]
    public async Task GoogleLoginAsync_FirstTimeUser_ReturnsOnboardingTokenForRoleSelection()
    {
        var (sut, users, oauthAccounts, sessions, _, googleValidator, _, _) = CreateSutWithGoogle();
        googleValidator.ValidTokens["valid_google_id_token"] = new GoogleTokenPayloadDto
        {
            ProviderUserId = "google-sub-001",
            Email = "minh.sv@gmail.com",
            EmailVerified = true,
            FullName = "Trần Minh",
            AvatarUrl = "https://lh3.googleusercontent.com/avatar.png"
        };

        var res = await sut.GoogleLoginAsync(new GoogleLoginRequestDto { IdToken = "valid_google_id_token" });

        Assert.True(res.RequiresRoleSelection);
        Assert.False(string.IsNullOrWhiteSpace(res.OnboardingToken));
        Assert.NotNull(res.GoogleProfile);
        Assert.Equal("minh.sv@gmail.com", res.GoogleProfile!.Email);
        Assert.Empty(users.Items);
        Assert.Empty(oauthAccounts.Items);
        Assert.Empty(sessions.Items);
    }

    [Fact]
    public async Task SelectRoleAsync_ValidOnboardingToken_CreatesActiveUserAndLinksGoogleAndIssuesTokens()
    {
        var (sut, users, oauthAccounts, sessions, _, googleValidator, _, _) = CreateSutWithGoogle();
        googleValidator.ValidTokens["valid_google_id_token"] = new GoogleTokenPayloadDto
        {
            ProviderUserId = "google-sub-002",
            Email = "linh.gv@gmail.com",
            EmailVerified = true,
            FullName = "Nguyễn Mỹ Linh",
            AvatarUrl = "https://lh3.googleusercontent.com/linh.png"
        };

        var googleRes = await sut.GoogleLoginAsync(new GoogleLoginRequestDto { IdToken = "valid_google_id_token" });
        var selectRes = await sut.SelectRoleAsync(new SelectRoleRequestDto
        {
            OnboardingToken = googleRes.OnboardingToken!,
            Role = "LECTURER"
        });

        Assert.False(string.IsNullOrWhiteSpace(selectRes.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(selectRes.RefreshToken));
        Assert.Equal("LECTURER", selectRes.User.Role);
        Assert.Equal("ACTIVE", selectRes.User.Status);
        Assert.Single(users.Items);
        Assert.Null(users.Items[0].PasswordHash);
        Assert.NotNull(users.Items[0].EmailVerifiedAt);
        Assert.Single(oauthAccounts.Items);
        Assert.Equal("GOOGLE", oauthAccounts.Items[0].Provider);
        Assert.Equal("google-sub-002", oauthAccounts.Items[0].ProviderUserId);
        Assert.Single(sessions.Items);
    }

    [Fact]
    public async Task GoogleLoginAsync_PendingEmailExistingUser_AutoLinksAndActivatesUser()
    {
        var (sut, users, oauthAccounts, sessions, _, googleValidator, hasher, _) = CreateSutWithGoogle();
        users.Items.Add(new User
        {
            Id = 15,
            Email = "an.sv@gmail.com",
            PasswordHash = hasher.HashPassword("ExamFlow@2026"),
            FullName = "Nguyễn Văn An",
            Role = "STUDENT",
            Status = "PENDING_EMAIL",
            TokenVersion = 1
        });
        googleValidator.ValidTokens["pending_user_token"] = new GoogleTokenPayloadDto
        {
            ProviderUserId = "google-sub-015",
            Email = "an.sv@gmail.com",
            EmailVerified = true,
            FullName = "Nguyễn Văn An",
            AvatarUrl = "https://lh3.googleusercontent.com/an.png"
        };

        var res = await sut.GoogleLoginAsync(new GoogleLoginRequestDto { IdToken = "pending_user_token" });

        Assert.False(res.RequiresRoleSelection);
        Assert.NotNull(res.User);
        Assert.Equal("ACTIVE", res.User!.Status);
        Assert.Equal("STUDENT", res.User.Role);
        Assert.Equal("ACTIVE", users.Items[0].Status);
        Assert.NotNull(users.Items[0].EmailVerifiedAt);
        Assert.Single(oauthAccounts.Items);
        Assert.Single(sessions.Items);
    }

    [Fact]
    public async Task GoogleLoginAsync_LockedLinkedUser_ThrowsForbidden()
    {
        var (sut, users, oauthAccounts, _, _, googleValidator, _, _) = CreateSutWithGoogle();
        var user = new User
        {
            Id = 20,
            Email = "locked.google@gmail.com",
            PasswordHash = null,
            FullName = "Locked Google User",
            Role = "STUDENT",
            Status = "LOCKED",
            TokenVersion = 1
        };
        users.Items.Add(user);
        oauthAccounts.Items.Add(new UserOauthAccount
        {
            Id = 1,
            UserId = 20,
            User = user,
            Provider = "GOOGLE",
            ProviderUserId = "google-sub-locked",
            ProviderEmail = "locked.google@gmail.com"
        });
        googleValidator.ValidTokens["locked_token"] = new GoogleTokenPayloadDto
        {
            ProviderUserId = "google-sub-locked",
            Email = "locked.google@gmail.com",
            EmailVerified = true,
            FullName = "Locked Google User"
        };

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            sut.GoogleLoginAsync(new GoogleLoginRequestDto { IdToken = "locked_token" }));

        Assert.Equal("Tài khoản của bạn đang bị khóa bởi quản trị viên.", ex.Message);
    }

    [Fact]
    public async Task GoogleLoginAsync_InvalidToken_ThrowsUnauthorized()
    {
        var (sut, _, _, _, _, _, _, _) = CreateSutWithGoogle();

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            sut.GoogleLoginAsync(new GoogleLoginRequestDto { IdToken = "bad_token" }));

        Assert.Equal("Token Google không hợp lệ hoặc đã hết hạn.", ex.Message);
    }

    [Fact]
    public async Task SelectRoleAsync_InvalidRoleOrAccessTokenInsteadOfOnboardingToken_ThrowsBadRequest()
    {
        var (sut, _, _, _, _, googleValidator, _, jwt) = CreateSutWithGoogle();
        googleValidator.ValidTokens["valid_google_id_token"] = new GoogleTokenPayloadDto
        {
            ProviderUserId = "google-sub-099",
            Email = "test99@gmail.com",
            EmailVerified = true,
            FullName = "Test 99"
        };
        var googleRes = await sut.GoogleLoginAsync(new GoogleLoginRequestDto { IdToken = "valid_google_id_token" });

        var roleEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            sut.SelectRoleAsync(new SelectRoleRequestDto
            {
                OnboardingToken = googleRes.OnboardingToken!,
                Role = "ADMIN"
            }));
        Assert.Equal("Vai trò được chọn chỉ có thể là Sinh viên hoặc Giảng viên.", roleEx.Message);

        var (normalAccessToken, _) = jwt.GenerateAccessToken(99, "test99@gmail.com", "Test 99", "STUDENT", 1);
        var tokenEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            sut.SelectRoleAsync(new SelectRoleRequestDto
            {
                OnboardingToken = normalAccessToken,
                Role = "STUDENT"
            }));
        Assert.Equal("Phiên chọn vai trò không hợp lệ hoặc đã hết hạn.", tokenEx.Message);
    }
}
