using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.SecurityAuditLog;

public sealed class SecurityAuditLogResponse{
      public Guid Id { get; set; }

    public Guid? UserId { get; set; }

    public string? UserEmail { get; set; }

    public SecurityEventType EventType { get; set; }

    public string Description { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

}
