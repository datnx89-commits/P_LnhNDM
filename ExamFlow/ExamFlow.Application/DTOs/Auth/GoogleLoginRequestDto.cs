using System.ComponentModel.DataAnnotations;

namespace ExamFlow.Application.DTOs.Auth;

public class GoogleLoginRequestDto
{
    [Required(ErrorMessage = "Thiếu mã xác thực Google.")]
    public string IdToken { get; set; } = string.Empty;
}
