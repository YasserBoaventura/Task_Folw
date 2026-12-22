using System;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Entites;

public sealed class SecurityAuditLog : BaseEntity{
  
    public Guid? UserId { get; set; }
                                         
    public string? UserEmail { get; set; }

    public SecurityEventType EventType { get; set; }

    public string Description { get; set; } = string.Empty;

 }
