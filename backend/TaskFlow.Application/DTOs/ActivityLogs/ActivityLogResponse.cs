using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.ActivityLogs;

public sealed class ActivityLogResponse{

    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Guid? ActorUserId { get; set; }

    public string ActorName { get; set; } = string.Empty;

    public ActivityAction Action { get; set; }

    public ActivityTargetType TargetType { get; set; }

    public Guid TargetId { get; set; }

    public string Description { get; set; } = string.Empty;

    public string? ChangesJson { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

}
