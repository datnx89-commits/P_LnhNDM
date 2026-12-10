namespace ExamFlow.Web.Models.Requests.Auth;

public class SelectRoleRequest
{
    public string OnboardingToken { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}
