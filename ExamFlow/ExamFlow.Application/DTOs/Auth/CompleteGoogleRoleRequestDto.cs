namespace ExamFlow.Application.DTOs.Auth;

public class CompleteGoogleRoleRequestDto
{
    public string OnboardingToken { get; set; } = string.Empty;

    public string Role { get; set; } = "STUDENT";
}
