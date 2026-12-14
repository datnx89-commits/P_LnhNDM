using System.Text.Json;
using ExamFlow.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Middleware;

// Bắt toàn bộ lỗi và trả JSON chuẩn RFC 9457 (application/problem+json).
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment? _environment;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment? environment = null)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (AppException ex)
        {
            await WriteProblemDetailsAsync(context, ex.StatusCode, ex.Title, ex.Message, ex.Code);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception while processing {Path}", context.Request.Path);
            string detail = _environment?.IsDevelopment() == true
                ? (ex.InnerException?.Message ?? ex.Message)
                : "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.";
            await WriteProblemDetailsAsync(context, 500, "Internal Server Error", detail, "INTERNAL_ERROR");
        }
    }

    private static async Task WriteProblemDetailsAsync(HttpContext context, int statusCode, string title, string detail, string? code)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json; charset=utf-8";

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["code"] = code ?? $"HTTP_{statusCode}";
        problem.Extensions["traceId"] = context.TraceIdentifier;

        string json = JsonSerializer.Serialize(problem, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
