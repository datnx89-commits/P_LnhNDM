using System.Net.Http.Json;
using System.Text.Json;
using ExamFlow.Application.DTOs;
using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Web.Services;

public class StudentApiClient
{
    private readonly HttpClient _http;

    public StudentApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<SubjectDto>> GetSubjectsAsync(CancellationToken cancellationToken = default)
    {
        var result = await _http.GetFromJsonAsync<List<SubjectDto>>("api/subjects", cancellationToken);
        return result ?? new List<SubjectDto>();
    }

    public async Task<List<GradeLevelDto>> GetGradeLevelsAsync(long studentId = 0, CancellationToken cancellationToken = default)
    {
        using var req = CreateRequest(HttpMethod.Get, "api/student/exams/grade-levels", studentId);
        using var resp = await _http.SendAsync(req, cancellationToken);
        resp.EnsureSuccessStatusCode();
        var result = await resp.Content.ReadFromJsonAsync<List<GradeLevelDto>>(cancellationToken: cancellationToken);
        return result ?? new List<GradeLevelDto>();
    }

    public async Task<List<StudentFolderDto>> GetPublicFoldersAsync(
        long? subjectId,
        long? gradeLevelId,
        long studentId = 0,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (subjectId.HasValue) query.Add($"subjectId={subjectId.Value}");
        if (gradeLevelId.HasValue) query.Add($"gradeLevelId={gradeLevelId.Value}");
        var url = "api/student/exams/folders" + (query.Count > 0 ? "?" + string.Join("&", query) : string.Empty);

        using var req = CreateRequest(HttpMethod.Get, url, studentId);
        using var resp = await _http.SendAsync(req, cancellationToken);
        resp.EnsureSuccessStatusCode();
        var result = await resp.Content.ReadFromJsonAsync<List<StudentFolderDto>>(cancellationToken: cancellationToken);
        return result ?? new List<StudentFolderDto>();
    }

    public async Task<PagedResultDto<PublicExamSummaryDto>> SearchPublicExamsAsync(
        long studentId,
        PublicExamFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>
        {
            $"page={Math.Max(1, filter.Page)}",
            $"pageSize={Math.Clamp(filter.PageSize, 1, 100)}"
        };
        if (filter.SubjectId.HasValue) query.Add($"subjectId={filter.SubjectId.Value}");
        if (filter.GradeLevelId.HasValue) query.Add($"gradeLevelId={filter.GradeLevelId.Value}");
        if (filter.FolderId.HasValue) query.Add($"folderId={filter.FolderId.Value}");
        if (!string.IsNullOrWhiteSpace(filter.Keyword)) query.Add($"keyword={Uri.EscapeDataString(filter.Keyword)}");
        if (!string.IsNullOrWhiteSpace(filter.LecturerName)) query.Add($"lecturerName={Uri.EscapeDataString(filter.LecturerName)}");
        if (!string.IsNullOrWhiteSpace(filter.AnswerVisibility)) query.Add($"answerVisibility={Uri.EscapeDataString(filter.AnswerVisibility)}");
        if (!string.IsNullOrWhiteSpace(filter.MaterialType)) query.Add($"materialType={Uri.EscapeDataString(filter.MaterialType)}");
        if (!string.IsNullOrWhiteSpace(filter.SortBy)) query.Add($"sortBy={Uri.EscapeDataString(filter.SortBy)}");

        using var req = CreateRequest(HttpMethod.Get, "api/student/exams?" + string.Join("&", query), studentId);
        using var resp = await _http.SendAsync(req, cancellationToken);
        resp.EnsureSuccessStatusCode();
        var result = await resp.Content.ReadFromJsonAsync<PagedResultDto<PublicExamSummaryDto>>(cancellationToken: cancellationToken);
        return result ?? new PagedResultDto<PublicExamSummaryDto>();
    }

    public async Task<PublicExamDetailDto?> GetExamDetailAsync(
        long studentId,
        long examId,
        CancellationToken cancellationToken = default)
    {
        using var req = CreateRequest(HttpMethod.Get, $"api/student/exams/{examId}", studentId);
        using var resp = await _http.SendAsync(req, cancellationToken);
        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<PublicExamDetailDto>(cancellationToken: cancellationToken);
    }

    public async Task<List<PublicExamSummaryDto>> GetBookmarksAsync(
        long studentId,
        CancellationToken cancellationToken = default)
    {
        using var req = CreateRequest(HttpMethod.Get, "api/student/exams/bookmarks", studentId);
        using var resp = await _http.SendAsync(req, cancellationToken);
        resp.EnsureSuccessStatusCode();
        var result = await resp.Content.ReadFromJsonAsync<List<PublicExamSummaryDto>>(cancellationToken: cancellationToken);
        return result ?? new List<PublicExamSummaryDto>();
    }

    public async Task<int> GetBookmarkCountAsync(long studentId, CancellationToken cancellationToken = default)
    {
        using var req = CreateRequest(HttpMethod.Get, "api/student/exams/bookmarks/count", studentId);
        using var resp = await _http.SendAsync(req, cancellationToken);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<int>(cancellationToken: cancellationToken);
    }

    public async Task<(bool Success, string? ErrorMessage)> AddBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default)
    {
        using var req = CreateRequest(HttpMethod.Post, $"api/student/exams/{examId}/bookmark", studentId);
        using var resp = await _http.SendAsync(req, cancellationToken);
        if (resp.IsSuccessStatusCode)
        {
            return (true, null);
        }

        return (false, await ExtractErrorMessageAsync(resp, "Could not bookmark this exam.", cancellationToken));
    }

    public async Task<(bool Success, string? ErrorMessage)> RemoveBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default)
    {
        using var req = CreateRequest(HttpMethod.Delete, $"api/student/exams/{examId}/bookmark", studentId);
        using var resp = await _http.SendAsync(req, cancellationToken);
        if (resp.IsSuccessStatusCode)
        {
            return (true, null);
        }

        return (false, await ExtractErrorMessageAsync(resp, "Could not remove bookmark.", cancellationToken));
    }

    public async Task<(bool Success, string? ErrorMessage)> SubmitErrorReportAsync(
        long studentId,
        CreateErrorReportRequest payload,
        CancellationToken cancellationToken = default)
    {
        using var req = CreateRequest(HttpMethod.Post, "api/student/exams/error-reports", studentId);
        req.Content = JsonContent.Create(payload);
        using var resp = await _http.SendAsync(req, cancellationToken);
        if (resp.IsSuccessStatusCode)
        {
            return (true, null);
        }

        return (false, await ExtractErrorMessageAsync(resp, "Failed to submit error report.", cancellationToken));
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string relativeUrl, long studentId)
    {
        var req = new HttpRequestMessage(method, relativeUrl);
        if (studentId > 0)
        {
            req.Headers.Add("X-Student-Id", studentId.ToString());
        }
        return req;
    }

    private static async Task<string> ExtractErrorMessageAsync(
        HttpResponseMessage response,
        string fallback,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(body))
        {
            return fallback;
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.String)
                {
                    return msg.GetString() ?? fallback;
                }
                if (doc.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                {
                    return title.GetString() ?? fallback;
                }
            }
        }
        catch (JsonException)
        {
            // Non-JSON plain text body
        }

        return body.Trim();
    }
}
