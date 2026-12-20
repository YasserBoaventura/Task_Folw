using System;
using TaskFlow.Application.DTOs.ActivityLogs;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.Interfaces.Services;

public interface IActivityLogService{



   Task RecordAsync(
        Guid projectId,
        Guid? actorUserId,
        string actorName,
        ActivityAction action,
        ActivityTargetType targetType,
        Guid targetId,
        string description,
        object? changes,
        CancellationToken cancellationToken);

    Task<ActivityLogPageResponse> GetProjectActivitiesAsync(
        Guid projectId,
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

}
