using ExamFlow.Application.DTOs.Auth;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IGoogleTokenValidator
{
    Task<GoogleTokenPayloadDto> ValidateIdTokenAsync(string idToken, CancellationToken cancellationToken = default);
}
