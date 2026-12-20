using System.Text.Json;
using TaskFlow.Application.DTOs.ActivityLogs;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Entites;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.Services;

public sealed class ActivityLogService : IActivityLogService{ 
    private readonly IActivityLogRepository _activityLogRepository;

    public ActivityLogService(IActivityLogRepository activityLogRepository){ 
        _activityLogRepository = activityLogRepository;
    }

    // Record a new activity.
    public async Task RecordAsync(
        Guid projectId,
        Guid? actorUserId,
        string actorName,
        ActivityAction action,
        ActivityTargetType targetType,
        Guid targetId,
        string description,
        object? changes,
        CancellationToken cancellationToken)
    {
        if (projectId == Guid.Empty)
            throw new ArgumentException("Invalid project ID.");

        if (targetId == Guid.Empty)
            throw new ArgumentException("Invalid target ID.");

        if (string.IsNullOrWhiteSpace(actorName))
            throw new ArgumentException("Actor name is required.");

        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description is required.");

        var changesJson = changes is null
            ? null
            : JsonSerializer.Serialize(changes);

        var activityLog = new ActivityLog
        {
            ProjectId = projectId,
            ActorUserId = actorUserId,
            ActorName = actorName,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            Description = description,
            ChangesJson = changesJson
        };

        await _activityLogRepository.AddAsync(
            activityLog,
            cancellationToken);

        await _activityLogRepository.SaveChangesAsync(
            cancellationToken);
    }

    // Get project activity history.
    public async Task<ActivityLogPageResponse> GetProjectActivitiesAsync(
        Guid projectId,
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (page < 1)
            page = 1;

        // Prevent excessively large requests.
        pageSize = Math.Clamp(pageSize, 1, 100);

        var isMember =
            await _activityLogRepository.IsUserProjectMemberAsync(
                projectId,
                userId,
                cancellationToken);

        if (!isMember)
        {
            throw new UnauthorizedAccessException(
                "Não tens permissão para consultar as atividades deste projeto.");
        }

        var activities =
            await _activityLogRepository.GetByProjectAsync(
                projectId,
                page,
                pageSize,
                cancellationToken);

        var totalCount =
            await _activityLogRepository.CountByProjectAsync(
                projectId,
                cancellationToken);

        var response = activities.Select(x =>
            new ActivityLogResponse
            {
                Id = x.Id,
                ProjectId = x.ProjectId,
                ActorUserId = x.ActorUserId,
                ActorName = x.ActorName,
                Action = x.Action,
                TargetType = x.TargetType,
                TargetId = x.TargetId,
                Description = x.Description,
                ChangesJson = x.ChangesJson,
                CreatedAt = x.CreatedAt
            }).ToList();

        return new ActivityLogPageResponse
        {
            Items = response,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}