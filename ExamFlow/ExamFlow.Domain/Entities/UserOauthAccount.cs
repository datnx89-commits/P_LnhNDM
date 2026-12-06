using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class UserOauthAccount
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public string Provider { get; set; } = null!;

    public string ProviderUserId { get; set; } = null!;

    public string ProviderEmail { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
