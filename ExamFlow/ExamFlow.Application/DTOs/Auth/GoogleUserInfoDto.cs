namespace ExamFlow.Application.DTOs.Auth;

public class GoogleUserInfoDto
{
    public string ProviderUserId { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string? AvatarUrl { get; set; }
}
