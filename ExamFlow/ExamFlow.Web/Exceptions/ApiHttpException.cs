namespace ExamFlow.Web.Exceptions;

public class ApiHttpException : Exception
{
    public int StatusCode { get; }

    public ApiHttpException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }
}
