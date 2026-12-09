using System.Net;
using System.Net.Http.Json;
using ExamFlow.Web.Exceptions;

namespace ExamFlow.Web.Helpers;

/// <summary>
/// Hàm dùng chung để kiểm tra lỗi text/plain và đọc JSON trả về từ Backend.
/// </summary>
public static class ApiResponseHelper
{
    public static async Task<TResponse?> ReadOrThrowAsync<TResponse>(HttpResponseMessage response)
    {
        await EnsureSuccessOrThrowAsync(response);

        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            return default;
        }

        return await response.Content.ReadFromJsonAsync<TResponse>();
    }

    public static async Task EnsureSuccessOrThrowAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var errorMessage = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(errorMessage))
        {
            errorMessage = $"Có lỗi xảy ra khi gọi API (HTTP {(int)response.StatusCode}).";
        }

        throw new ApiHttpException((int)response.StatusCode, errorMessage.Trim());
    }
}
