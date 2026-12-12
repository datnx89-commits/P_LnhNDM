namespace ExamFlow.Application.DTOs.Admin;

public class AdminUserDto
{
    public long Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public int TokenVersion { get; set; }

    public string? LockReason { get; set; }

    public DateTime? EmailVerifiedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

public class AdminUserQueryDto
{
    public string? Role { get; set; }

    public string? Status { get; set; }

    public string? Q { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;

    public string? Sort { get; set; } = "-createdAt";
}

public class AdminCreateUserRequestDto
{
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public string? Phone { get; set; }
}

public class AdminUpdateUserRequestDto
{
    public string? FullName { get; set; }

    public string? Phone { get; set; }

    public string? Role { get; set; }
}

public class AdminUpdateUserStatusRequestDto
{
    public string Status { get; set; } = string.Empty;

    public string? Reason { get; set; }
}
