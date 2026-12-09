namespace ExamFlow.Web.Models.Requests.Admin;

public class AdminCategoryRequest
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsHidden { get; set; }
}
