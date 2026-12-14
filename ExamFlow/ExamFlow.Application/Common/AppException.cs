namespace ExamFlow.Application.Common;

// Exception nghiệp vụ để Service trả về đúng HTTP status code mà không phụ thuộc ASP.NET.
public class AppException : Exception
{
    public int StatusCode { get; }

    public string Title { get; }

    public string? Code { get; }

    public AppException(int statusCode, string message, string? title = null, string? code = null)
        : base(message)
    {
        StatusCode = statusCode;
        Title = title ?? GetDefaultTitle(statusCode);
        Code = code;
    }

    private static string GetDefaultTitle(int statusCode) => statusCode switch
    {
        400 => "Bad Request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not Found",
        409 => "Conflict",
        422 => "Unprocessable Entity",
        429 => "Too Many Requests",
        _ => "Application Error"
    };
}
