using System.Text;
using ExamFlow.Application.Exceptions;

namespace ExamFlow.API.Middlewares;

/// <summary>
/// Returns strictly plain-text error messages without extra JSON metadata (API Design Section 1.4).
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (AppException ex)
        {
            await WritePlainTextErrorAsync(context, ex.StatusCode, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception while processing {Method} {Path}", context.Request.Method, context.Request.Path);
            await WritePlainTextErrorAsync(context, StatusCodes.Status500InternalServerError, "Đã xảy ra lỗi hệ thống, vui lòng thử lại sau.");
        }
    }

    private static async Task WritePlainTextErrorAsync(HttpContext context, int statusCode, string message)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.WriteAsync(message, Encoding.UTF8);
    }
}
