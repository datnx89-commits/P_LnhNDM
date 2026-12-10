using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ExamFlow.Web.Helpers;
using ExamFlow.Web.Models.Requests.Auth;
using ExamFlow.Web.Services.Interfaces;

namespace ExamFlow.Web.Services.Implementations;

/// <summary>
/// Client dùng chung cho các API nghiệp vụ khác:
/// tự gắn JWT AccessToken từ Cookie và gọi IAuthApiService làm mới token khi gặp 401.
/// </summary>
public class ApiClientService : IApiClientService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenCookieService _tokenCookie;
    private readonly IAuthApiService _authApiService;
    private readonly ILogger<ApiClientService> _logger;

    public ApiClientService(
        HttpClient httpClient,
        ITokenCookieService tokenCookie,
        IAuthApiService authApiService,
        ILogger<ApiClientService> logger)
    {
        _httpClient = httpClient;
        _tokenCookie = tokenCookie;
        _authApiService = authApiService;
        _logger = logger;
    }

    public Task<TResponse?> GetAsync<TResponse>(string endpoint) =>
        SendAndReadAsync<TResponse>(() => _httpClient.GetAsync(endpoint));

    public Task<TResponse?> PostAsync<TRequest, TResponse>(string endpoint, TRequest requestBody) =>
        SendAndReadAsync<TResponse>(() => _httpClient.PostAsJsonAsync(endpoint, requestBody));

    public async Task PostNoResultAsync<TRequest>(string endpoint, TRequest requestBody)
    {
        var response = await SendWithAutoRefreshAsync(() => _httpClient.PostAsJsonAsync(endpoint, requestBody));
        await ApiResponseHelper.EnsureSuccessOrThrowAsync(response);
    }

    public Task<TResponse?> PutAsync<TRequest, TResponse>(string endpoint, TRequest requestBody) =>
        SendAndReadAsync<TResponse>(() => _httpClient.PutAsJsonAsync(endpoint, requestBody));

    public Task<TResponse?> PatchAsync<TRequest, TResponse>(string endpoint, TRequest requestBody) =>
        SendAndReadAsync<TResponse>(() => _httpClient.PatchAsJsonAsync(endpoint, requestBody));

    public async Task DeleteAsync(string endpoint)
    {
        var response = await SendWithAutoRefreshAsync(() => _httpClient.DeleteAsync(endpoint));
        await ApiResponseHelper.EnsureSuccessOrThrowAsync(response);
    }

    public async Task DeleteWithBodyAsync<TRequest>(string endpoint, TRequest requestBody)
    {
        var response = await SendWithAutoRefreshAsync(() =>
        {
            var request = new HttpRequestMessage(HttpMethod.Delete, endpoint);
            request.Content = JsonContent.Create(requestBody);
            return _httpClient.SendAsync(request);
        });
        await ApiResponseHelper.EnsureSuccessOrThrowAsync(response);
    }

    public async Task<TResponse?> UploadFileAsync<TResponse>(string endpoint, MultipartFormDataContent formData)
    {
        SetBearerToken(_tokenCookie.GetAccessToken());
        var response = await _httpClient.PostAsync(endpoint, formData);
        return await ApiResponseHelper.ReadOrThrowAsync<TResponse>(response);
    }

    private async Task<TResponse?> SendAndReadAsync<TResponse>(Func<Task<HttpResponseMessage>> sendRequest)
    {
        var response = await SendWithAutoRefreshAsync(sendRequest);
        return await ApiResponseHelper.ReadOrThrowAsync<TResponse>(response);
    }

    private async Task<HttpResponseMessage> SendWithAutoRefreshAsync(Func<Task<HttpResponseMessage>> sendRequest)
    {
        SetBearerToken(_tokenCookie.GetAccessToken());
        var response = await sendRequest();
        _logger.LogInformation("[FE -> API] {Method} {Uri} => {StatusCode}",
            response.RequestMessage?.Method,
            response.RequestMessage?.RequestUri,
            (int)response.StatusCode);

        if (response.StatusCode == HttpStatusCode.Unauthorized && !string.IsNullOrWhiteSpace(_tokenCookie.GetRefreshToken()))
        {
            var newAccessToken = await TryRefreshTokenAsync();
            if (!string.IsNullOrWhiteSpace(newAccessToken))
            {
                response.Dispose();
                SetBearerToken(newAccessToken);
                response = await sendRequest();
                _logger.LogInformation("[FE -> API Retry] {Method} {Uri} => {StatusCode}",
                    response.RequestMessage?.Method,
                    response.RequestMessage?.RequestUri,
                    (int)response.StatusCode);
            }
        }

        return response;
    }

    private async Task<string?> TryRefreshTokenAsync()
    {
        var refreshToken = _tokenCookie.GetRefreshToken();
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        try
        {
            var authData = await _authApiService.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = refreshToken });
            if (authData == null || string.IsNullOrWhiteSpace(authData.AccessToken))
            {
                _tokenCookie.ClearTokens();
                return null;
            }

            _tokenCookie.SaveTokens(authData.AccessToken, authData.RefreshToken, authData.ExpiresAt);
            return authData.AccessToken;
        }
        catch
        {
            _tokenCookie.ClearTokens();
            return null;
        }
    }

    private void SetBearerToken(string? accessToken)
    {
        _httpClient.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(accessToken)
            ? null
            : new AuthenticationHeaderValue("Bearer", accessToken);
    }
}
