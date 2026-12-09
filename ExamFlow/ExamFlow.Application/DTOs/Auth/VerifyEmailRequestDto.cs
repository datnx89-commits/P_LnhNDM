using System.ComponentModel.DataAnnotations;

namespace ExamFlow.Application.DTOs.Auth;

public class VerifyEmailRequestDto
{
    [Required(ErrorMessage = "Email không được để trống.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mã xác thực không được để trống.")]
    public string Token { get; set; } = string.Empty;
}
