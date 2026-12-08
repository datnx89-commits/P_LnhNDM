using System.ComponentModel.DataAnnotations;

namespace ExamFlow.Application.DTOs.Auth;

public class ResetPasswordRequestDto
{
    [Required(ErrorMessage = "Email không được để trống.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mã khôi phục không được để trống.")]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu mới không được để trống.")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu xác nhận không được để trống.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
