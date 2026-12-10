using ExamFlow.Web.Models.Requests.Auth;
using ExamFlow.Web.Models.Responses.Auth;

namespace ExamFlow.Web.Services.Interfaces;

/// <summary>
/// Client dùng chung cho toàn hệ thống gọi HTTP API tới Backend (hỗ trợ Login, tự gắn JWT Cookie & Refresh Token).
/// </summary>
public interface IAuthorizedApiClient
{
    Task<AuthResponseDto?> LoginAsync(LoginRequest request);
    Task<TResponse?> GetAsync<TResponse>(string endpoint);
    Task<TResponse?> PostAsync<TRequest, TResponse>(string endpoint, TRequest requestBody);
    Task PostNoResultAsync<TRequest>(string endpoint, TRequest requestBody);
    Task<TResponse?> PutAsync<TRequest, TResponse>(string endpoint, TRequest requestBody);
    Task<TResponse?> PatchAsync<TRequest, TResponse>(string endpoint, TRequest requestBody);
    Task DeleteAsync(string endpoint);
    Task DeleteWithBodyAsync<TRequest>(string endpoint, TRequest requestBody);
    Task<TResponse?> UploadFileAsync<TResponse>(string endpoint, MultipartFormDataContent formData);
}
