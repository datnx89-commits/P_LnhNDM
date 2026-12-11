namespace ExamFlow.Application.DTOs.Auth;

public class GoogleLoginResponseDto
{
    public bool RequiresRoleSelection { get; set; }

    public string? OnboardingToken { get; set; }

    public string? AccessToken { get; set; }

    public string? RefreshToken { get; set; }

    public AuthUserDto? User { get; set; }
}
