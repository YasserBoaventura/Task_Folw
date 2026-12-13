using System;
using TaskFlow.Domain.Common;

namespace TaskFlow.Domain.Entites;

public class PasswordResetCode :BaseEntity{

    public Guid UserId { get; set; }
  
    public string CodeHash { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? UsedAt { get; set; }

    public int Attempts { get; set; }

    public ApplicationUser User { get; set; } = null!;

}
