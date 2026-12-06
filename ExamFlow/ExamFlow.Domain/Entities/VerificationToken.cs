using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class VerificationToken
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public string TokenPurpose { get; set; } = null!;

    public string TokenHash { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }

    public DateTime? UsedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
