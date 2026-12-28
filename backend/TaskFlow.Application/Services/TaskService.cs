using System;
using TaskFlow.Application.DTOs.Notifications;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Application.Exceptions;
using TaskFlow.Application.Exceptions.Tasks;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Entites;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.Services;

public sealed class TaskService : ITaskService{

    private readonly ITaskRepository _taskRepository;
    private readonly INotificationService _notificationService;
    private readonly IActivityLogService _activityLogService;
  
    public TaskService(ITaskRepository taskRepository, INotificationService notificationService,IActivityLogService activityLogService){ 
        _taskRepository = taskRepository;
        _notificationService = notificationService;
     _activityLogService =activityLogService;
    }

    public async Task<TaskResponse> CreateAsync(Guid projectId,Guid userId,string actorName,
    CreateTaskRequest request,  CancellationToken cancellationToken)
 {
    var project = await GetProjectAsync(
        projectId,
        cancellationToken);

    var membership = GetMembership(project, userId);

    if (project.IsArchived)
        throw new InvalidOperationException(
            "Não é possível criar tarefas num projeto arquivado.");

    ValidateDates(request.StartDate, request.DueDate);

    // Validate task assignment.
    if (request.AssignedToId.HasValue &&!project.Members.Any(m =>
            m.UserId == request.AssignedToId.Value)){ 
        throw new TaskAssignmentException();
    }

 var position = await _taskRepository.GetNextPositionAsync(
        projectId,
        cancellationToken);


    var task = new TaskItem { 
        ProjectId = projectId,
        CreatedById = userId,
        AssignedToId = request.AssignedToId,
        Title = request.Title.Trim(),
        Description = request.Description,
        Status = StatusTask.ToDo,
        Priority = request.Priority,
        StartDate = request.StartDate,
        DueDate = request.DueDate,
        Position = position
    };

    
    await _taskRepository.AddAsync(
        task,
        cancellationToken);

    await _taskRepository.SaveChangesAsync(
        cancellationToken);

    // Record activity.
    await _activityLogService.RecordAsync(
        projectId: project.Id,
        actorUserId: userId,
        actorName: actorName,
        action: ActivityAction.Created,
        targetType: ActivityTargetType.TaskItem,
        targetId: task.Id,
        description: $"Created task '{task.Title}'",
        changes: new
        {
            task.Title,
            task.Priority,
            task.Status,
            task.AssignedToId,
            task.StartDate,
            task.DueDate
        },
        cancellationToken: cancellationToken
    );

    // Notify assigned user.
    if (request.AssignedToId.HasValue)
    {
        await NotifyUserAsync(
            request.AssignedToId.Value,
            "Nova tarefa atribuída",
            $"Foi-te atribuída a tarefa: {task.Title}.",
            NotificationType.TaskAssigned,
            cancellationToken);
    }

    return MapToResponse(task);
}

    public async Task<List<TaskResponse>> GetByProjectAsync(Guid projectId,Guid userId,
        CancellationToken cancellationToken){

        var project = await GetProjectAsync(projectId, cancellationToken);

        GetMembership(project, userId);

        var tasks = await _taskRepository.GetByProjectAsync(
            projectId, cancellationToken);

        return tasks.Select(MapToResponse).ToList();
    }

    public async Task<TaskResponse> GetByIdAsync(
        Guid projectId,
        Guid taskId,
        Guid userId, 
        CancellationToken cancellationToken){     
        var project = await GetProjectAsync(projectId, cancellationToken);

        GetMembership(project, userId);

        var task = await GetTaskAsync(
            projectId, taskId, cancellationToken);

        return MapToResponse(task);
    }

    public async Task<TaskResponse> UpdateAsync(Guid projectId,Guid taskId,Guid userId,string actorName, UpdateTaskRequest request,CancellationToken cancellationToken){     
        var project = await GetProjectAsync(projectId, cancellationToken);

        var membership = GetMembership(project, userId);

        var task = await GetTaskAsync(
            projectId, taskId, cancellationToken);

        EnsureCanManageTask(task, membership, userId);

        EnsureProjectNotArchived(project);

        ValidateDates(request.StartDate, request.DueDate);


        var oldValues = new
        {
            task.Title,
            task.Description,
            task.Priority,
            task.StartDate,
            task.DueDate
        };
        task.Title = request.Title.Trim();
        task.Description = request.Description;
        task.Priority = request.Priority;
        task.StartDate = request.StartDate;
        task.DueDate = request.DueDate;

        var newValues = new
        {
            task.Title,
            task.Description,
            task.Priority,
            task.StartDate,
            task.DueDate
        };
        await _taskRepository.SaveChangesAsync(cancellationToken);

        // Notifica o responsável pela tarefa.
        if (task.AssignedToId.HasValue && task.AssignedToId.Value != userId){
            await NotifyUserAsync(
                task.AssignedToId.Value,
                "Tarefa actualizada",
                $"A tarefa '{task.Title}' foi actualizada.",
                NotificationType.TaskUpdated,
                cancellationToken);
        }

    await _activityLogService.RecordAsync(
        projectId: task.ProjectId,
        actorUserId: userId,
        actorName: actorName,
        action: ActivityAction.Updated,
        targetType: ActivityTargetType.TaskItem,
        targetId: task.Id,
        description: $"Updated task '{task.Title}'",
        
        changes: new{
            OldValues = oldValues,
            NewValues = newValues
        },
        cancellationToken: cancellationToken
    );
        return MapToResponse(task);
    }
    

    
public async Task DeleteAsync(Guid projectId,Guid taskId,Guid userId,string actorName,
    CancellationToken cancellationToken){  

    var project = await GetProjectAsync(
        projectId,
        cancellationToken);

    var membership = GetMembership(project, userId);

    var task = await GetTaskAsync(
        projectId,
        taskId,
        cancellationToken);

    EnsureCanManageTask(task, membership, userId);
    EnsureProjectNotArchived(project);

    var recipients = new HashSet<Guid>();

    if (task.CreatedById != userId)
        recipients.Add(task.CreatedById);

    if (task.AssignedToId.HasValue && task.AssignedToId.Value != userId){ 
        recipients.Add(task.AssignedToId.Value);
    }

    // Capture task information before deletion.
    var taskSnapshot = new{ 
        task.Title,
        task.Status,
        task.Priority,
        task.AssignedToId
    };

    var deletedTaskId = task.Id;
    var deletedProjectId = task.ProjectId;


    _taskRepository.Delete(task);

    await _taskRepository.SaveChangesAsync(
        cancellationToken);

    // Record activity.
    await _activityLogService.RecordAsync(
        projectId: deletedProjectId,
        actorUserId: userId,
        actorName: actorName,
        action: ActivityAction.Deleted,
        targetType: ActivityTargetType.TaskItem,
        targetId: deletedTaskId,
        description: $"Deleted task '{taskSnapshot.Title}'",
        changes: taskSnapshot,
        cancellationToken: cancellationToken
    );

    foreach (var recipientId in recipients)
    {
        await NotifyUserAsync(
            recipientId,
            "Tarefa eliminada",
            $"A tarefa '{taskSnapshot.Title}' foi eliminada do projeto.",
            NotificationType.TaskDeleted,
            cancellationToken);
    }
}

    public async Task<TaskResponse> UpdateStatusAsync(Guid projectId,Guid taskId,Guid userId, string actorName, 
        UpdateTaskStatusRequest request,CancellationToken cancellationToken){

         var project = await GetProjectAsync(projectId, cancellationToken);

        var membership = GetMembership(project, userId);

        var task = await GetTaskAsync(projectId, taskId, cancellationToken);

        EnsureCanManageTask(task, membership, userId);
        EnsureProjectNotArchived(project);


            var oldStatus = task.Status;

            task.Status = request.Status;
 
            if (request.Status == StatusTask.Completed &&
                oldStatus != StatusTask.Completed)
            {
                task.CompletedAt = DateTimeOffset.UtcNow;
            }
            else if (request.Status != StatusTask.Completed)
            {
                task.CompletedAt = null;
            }
        

        await _taskRepository.SaveChangesAsync(cancellationToken);

        var recipients = new HashSet<Guid>();

            if (task.CreatedById != userId) recipients.Add(task.CreatedById);

            if (task.AssignedToId.HasValue && task.AssignedToId.Value != userId)
            {
                recipients.Add(task.AssignedToId.Value);
            }

            foreach (var recipientId in recipients)
            {
                await NotifyUserAsync(
                    recipientId,
                    "Estado da tarefa alterado",
                    $"O estado da tarefa '{task.Title}' foi alterado para {task.Status}.",
                    NotificationType.TaskStatusChanged,
                    cancellationToken);
            }

 await _activityLogService.RecordAsync(
            projectId: projectId,
            actorUserId: userId,
            actorName: actorName,
            action: ActivityAction.StatusChanged,
            targetType: ActivityTargetType.TaskItem,
            targetId: task.Id,
            description: $"Changed status of task '{task.Title}' from {oldStatus} to {task.Status}",
            changes: new
            {
                OldStatus = oldStatus,
                NewStatus = task.Status
            },
            cancellationToken: cancellationToken
        );

        return MapToResponse(task);
    }

   public async Task<TaskResponse> AssignAsync(Guid projectId,Guid taskId,Guid userId,string actorName,
        AssignTaskRequest request,CancellationToken cancellationToken)
    {

    var project = await GetProjectAsync(projectId, cancellationToken);

    var membership = GetMembership(project, userId);

    if (membership.Role == ProjectRole.Member)
        throw new TaskForbiddenException();

    EnsureProjectNotArchived(project);

    var task = await GetTaskAsync(
        projectId, taskId, cancellationToken);

    if (request.AssignedToId.HasValue && !project.Members.Any(m =>
            m.UserId == request.AssignedToId.Value))
    {
        throw new TaskAssignmentException();
    }

    var previousAssigneeId = task.AssignedToId;
    var newAssigneeId = request.AssignedToId;

    // Evita notificações se não houve alteração.
    if (previousAssigneeId == newAssigneeId)
        return MapToResponse(task);

    task.AssignedToId = newAssigneeId;

    await _taskRepository.SaveChangesAsync(cancellationToken);


        var action = newAssigneeId.HasValue
            ? ActivityAction.Assigned
            : ActivityAction.Unassigned;

        var description = newAssigneeId.HasValue
            ? $"Assigned task '{task.Title}'"
            : $"Unassigned task '{task.Title}'";

        await _activityLogService.RecordAsync(
            projectId: task.ProjectId,
            actorUserId: userId,
            actorName: actorName,
            action: action,
            targetType: ActivityTargetType.TaskItem,
            targetId: task.Id,
            description: description,
            changes: new
            {
                OldAssigneeId = previousAssigneeId,
                NewAssigneeId = newAssigneeId
            },
            cancellationToken: cancellationToken
);
    // Notifica o responsável anterior.
    if (previousAssigneeId.HasValue &&
        previousAssigneeId.Value != userId)
    {
        await NotifyUserAsync(
            previousAssigneeId.Value,
            "Atribuição de tarefa alterada",
            $"A tarefa '{task.Title}' deixou de estar atribuída a ti.",
            NotificationType.TaskUpdated,
            cancellationToken);
    }

    // Notifica o novo responsável.
    if (newAssigneeId.HasValue &&
        newAssigneeId.Value != userId)
    {
        await NotifyUserAsync(
            newAssigneeId.Value,
            "Nova tarefa atribuída",
            $"Foi-te atribuída a tarefa: {task.Title}.",
            NotificationType.TaskAssigned,
            cancellationToken);
    }

    return MapToResponse(task);
}
    private async Task<Project> GetProjectAsync( Guid projectId, CancellationToken cancellationToken){ 
        return await _taskRepository.GetProjectAsync(
            projectId, cancellationToken)
            ?? throw new ProjectNotFoundException();
    }

        private async Task NotifyUserAsync(Guid userId,string title,string message,NotificationType type,
            CancellationToken cancellationToken){

        await _notificationService.CreateAsync(
            new CreateNotificationRequest
            {
                UserId = userId,
                Title = title,
                Message = message,
                Type = type,
                SendEmail = true
            },
            cancellationToken);
        }
    private async Task<TaskItem> GetTaskAsync(Guid projectId,Guid taskId,
        CancellationToken cancellationToken){

        return await _taskRepository.GetByIdAsync(
            projectId, taskId, cancellationToken)
            ?? throw new TaskNotFoundException();
    }

    private static ProjectMember GetMembership(Project project,Guid userId)
    {
        return project.Members.FirstOrDefault(m => m.UserId == userId)
            ?? throw new ProjectForbiddenException();
    }

    private static void EnsureCanManageTask(TaskItem task,ProjectMember membership,Guid userId)
    {
        if (membership.Role == ProjectRole.Owner ||
            membership.Role == ProjectRole.Admin)
            return;

        if (task.CreatedById != userId &&
            task.AssignedToId != userId)
        {
            throw new TaskForbiddenException();
        }
    }

    private static void EnsureProjectNotArchived(Project project){
        if (project.IsArchived)
            throw new InvalidOperationException(
                "Não é possível alterar tarefas de um projeto arquivado.");
    }

    private static void ValidateDates(DateOnly? startDate, DateOnly? dueDate)
    {
        if (startDate.HasValue &&
            dueDate.HasValue &&
            dueDate.Value < startDate.Value)
        {
            throw new ArgumentException(
                "A data de conclusão não pode ser anterior à data de início.");
        }
    }


    private static TaskResponse MapToResponse(TaskItem task)
    {
        return new TaskResponse
        {
            Id = task.Id,
            ProjectId = task.ProjectId,
            CreatedById = task.CreatedById,
            AssignedToId = task.AssignedToId,
            Title = task.Title,
            Description = task.Description,
            Status = task.Status,
            Priority = task.Priority, 
            StartDate = task.StartDate,
            DueDate = task.DueDate,
            Position = task.Position,
            CreatedAt = task.CreatedAt,
            UpdatedAt = task.UpdatedAt
        };
    }
}


