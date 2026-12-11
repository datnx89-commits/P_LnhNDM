namespace ExamFlow.Application.DTOs.Auth;

public class AuthUserDto
{
    public long Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? AvatarUrl { get; set; }

    public string? Phone { get; set; }
}
