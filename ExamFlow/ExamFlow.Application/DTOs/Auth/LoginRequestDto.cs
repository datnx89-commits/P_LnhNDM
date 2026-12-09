using System.ComponentModel.DataAnnotations;

namespace ExamFlow.Application.DTOs.Auth;

public class LoginRequestDto
{
    [Required(ErrorMessage = "Vui lòng nhập đầy đủ email và mật khẩu.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập đầy đủ email và mật khẩu.")]
    public string Password { get; set; } = string.Empty;
}
