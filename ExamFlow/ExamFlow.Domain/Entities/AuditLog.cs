using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class AuditLog
{
    public long Id { get; set; }

    public long ActorId { get; set; }

    public string Action { get; set; } = null!;

    public string TargetType { get; set; } = null!;

    public long TargetId { get; set; }

    public string? DetailsJson { get; set; }

    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User Actor { get; set; } = null!;
}
