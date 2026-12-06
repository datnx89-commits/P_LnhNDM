using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class UserSession
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public string RefreshTokenHash { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
