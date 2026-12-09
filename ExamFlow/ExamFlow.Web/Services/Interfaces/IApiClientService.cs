namespace ExamFlow.Web.Services.Interfaces;

/// <summary>
/// Client dùng chung để gọi các API nghiệp vụ khác (Lecturer, Student, Admin, Profile, Catalog).
/// Không xử lý Login/Register (việc đó thuộc về IAuthApiService).
/// </summary>
public interface IApiClientService
{
    Task<TResponse?> GetAsync<TResponse>(string endpoint);
    Task<TResponse?> PostAsync<TRequest, TResponse>(string endpoint, TRequest requestBody);
    Task PostNoResultAsync<TRequest>(string endpoint, TRequest requestBody);
    Task<TResponse?> PutAsync<TRequest, TResponse>(string endpoint, TRequest requestBody);
    Task<TResponse?> PatchAsync<TRequest, TResponse>(string endpoint, TRequest requestBody);
    Task DeleteAsync(string endpoint);
    Task DeleteWithBodyAsync<TRequest>(string endpoint, TRequest requestBody);
    Task<TResponse?> UploadFileAsync<TResponse>(string endpoint, MultipartFormDataContent formData);
}
