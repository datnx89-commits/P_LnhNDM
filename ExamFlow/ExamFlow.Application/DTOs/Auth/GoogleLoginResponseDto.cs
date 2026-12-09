namespace ExamFlow.Application.DTOs.Auth;

public class GoogleLoginResponseDto
{
    public bool RequiresRoleSelection { get; set; }
    public string? OnboardingToken { get; set; }
    public GoogleProfileDto? GoogleProfile { get; set; }
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? RefreshExpiresAt { get; set; }
    public AuthUserDto? User { get; set; }
}
