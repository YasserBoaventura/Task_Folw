using System;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Entites;

public class ActivityLog : BaseEntity{

   public Guid ProjectId { get; set; }

    public Guid? ActorUserId { get; set; }

    public string ActorName { get; set; } = string.Empty;

    public ActivityAction Action { get; set; }

    public ActivityTargetType TargetType { get; set; }

    public Guid TargetId { get; set; }

    public string Description { get; set; } = string.Empty;

    public string? ChangesJson { get; set; }

}
