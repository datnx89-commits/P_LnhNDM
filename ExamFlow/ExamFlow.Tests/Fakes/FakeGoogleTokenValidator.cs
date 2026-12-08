using ExamFlow.Application.DTOs.Auth;
using ExamFlow.Application.Exceptions;
using ExamFlow.Application.Interfaces.IServices;

namespace ExamFlow.Tests.Fakes;

internal sealed class FakeGoogleTokenValidator : IGoogleTokenValidator
{
    public Dictionary<string, GoogleTokenPayloadDto> ValidTokens { get; } = new();

    public Task<GoogleTokenPayloadDto> ValidateIdTokenAsync(string idToken, CancellationToken cancellationToken = default)
    {
        if (!ValidTokens.TryGetValue(idToken, out var payload))
            throw new UnauthorizedException("Token Google không hợp lệ hoặc đã hết hạn.");

        return Task.FromResult(payload);
    }
}
