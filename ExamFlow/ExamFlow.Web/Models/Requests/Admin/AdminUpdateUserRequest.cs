namespace ExamFlow.Web.Models.Requests.Admin;

public class AdminUpdateUserRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}
