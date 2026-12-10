namespace ExamFlow.Web.Models.Responses.Auth;

public class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public bool RequiresRoleSelection { get; set; }
    public string? OnboardingToken { get; set; }
    public UserDto User { get; set; } = new();
}
