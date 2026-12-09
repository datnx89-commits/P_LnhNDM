using System.ComponentModel.DataAnnotations;

namespace ExamFlow.Application.DTOs.Auth;

public class SelectRoleRequestDto
{
    [Required(ErrorMessage = "Phiên chọn vai trò không hợp lệ hoặc đã hết hạn.")]
    public string OnboardingToken { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vai trò được chọn chỉ có thể là Sinh viên hoặc Giảng viên.")]
    public string Role { get; set; } = string.Empty;
}
