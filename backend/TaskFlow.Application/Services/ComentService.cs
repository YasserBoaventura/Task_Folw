using System;
using TaskFlow.Application.DTOs.Coments;
using TaskFlow.Application.DTOs.Notifications;
using TaskFlow.Application.Exceptions;
using TaskFlow.Application.Exceptions.Coments;
using TaskFlow.Application.Exceptions.Tasks;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Entites;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.Services;

public sealed class CommentService: ICommentService{

    private readonly ICommentRepository _commentRepository;
    private readonly INotificationService _notificationService;

    private readonly IActivityLogService _activityLogService;
    public CommentService(ICommentRepository commentRepository,
    IActivityLogService activityLogService, INotificationService notificationService ){
        _commentRepository = commentRepository;
        _notificationService = notificationService;
         _activityLogService =activityLogService; 
    }

  public async Task<CommentResponse> CreateAsync(Guid projectId,Guid taskId,Guid userId,
    string actorName,
    CreateCommentRequest request,
    CancellationToken cancellationToken){ 
    var (project, task, membership) = await GetContextAsync(
        projectId,
        taskId,
        userId,
        cancellationToken);

    if (project.IsArchived)
        throw new InvalidOperationException(
            "Não é possível comentar em tarefas de um projeto arquivado.");

    var content = request.Content?.Trim();

    if (string.IsNullOrWhiteSpace(content))
        throw new InvalidCommentException();

    var comment = new Comment
    {
        TaskId = task.Id,
        UserId = userId,
        Content = content
    };

    await _commentRepository.AddAsync(
        comment,
        cancellationToken);

    await _commentRepository.SaveChangesAsync(
        cancellationToken);

    // Record activity
    await _activityLogService.RecordAsync(
        projectId: project.Id,
        actorUserId: userId,
        actorName: actorName,
        action: ActivityAction.CommentAdded,
        targetType: ActivityTargetType.Comment,
        targetId: comment.Id,
        description: $"Added a comment to task '{task.Title}'",
        changes: new
        {
            CommentId = comment.Id,
            TaskId = task.Id
        },
        cancellationToken: cancellationToken
    );

    // Load author for response mapping
    comment.User = membership.User;

    // Notify task creator
    if (task.CreatedById != userId)
    {
        await _notificationService.CreateAsync(
            new CreateNotificationRequest
            {
                UserId = task.CreatedById,
                Title = "Novo comentário",
                Message = $"Foi adicionado um comentário à tarefa {task.Title}.",
                Type = NotificationType.TaskCommented,
                SendEmail = true
            },
            cancellationToken);
    }

    return MapToResponse(comment);
}

    public async Task<List<CommentResponse>> GetByTaskAsync(
        Guid projectId,
        Guid taskId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        await GetContextAsync(
            projectId, taskId, userId, cancellationToken);

        var comments = await _commentRepository.GetByTaskAsync(
            taskId, cancellationToken);

        return comments.Select(MapToResponse).ToList();
    }

    public async Task<CommentResponse> GetByIdAsync(
        Guid projectId,
        Guid taskId,
        Guid commentId,
        Guid userId,
        CancellationToken cancellationToken){

        await GetContextAsync(
            projectId, taskId, userId, cancellationToken);

        var comment = await GetCommentAsync(
            taskId, commentId, cancellationToken);

        return MapToResponse(comment);
    }

public async Task<CommentResponse> UpdateAsync(Guid projectId,Guid taskId,Guid commentId,
    Guid userId,
    string actorName,
    UpdateCommentRequest request,
    CancellationToken cancellationToken){
    var (project, task, membership) = await GetContextAsync(
        projectId,
        taskId,
        userId,
        cancellationToken);

        if (project.IsArchived)
            throw new InvalidOperationException(
                "Não é possível editar comentários de um projeto arquivado.");

        var comment = await GetCommentAsync(
            taskId,
            commentId,
            cancellationToken);

        if (comment.UserId != userId)
            throw new CommentForbiddenException();

        var content = request.Content?.Trim();

        if (string.IsNullOrWhiteSpace(content))
            throw new InvalidCommentException();

    var oldContent = comment.Content;

    comment.Content = content;

        await _commentRepository.SaveChangesAsync(
            cancellationToken);

        // Record activity
        await _activityLogService.RecordAsync(
            projectId: project.Id,
            actorUserId: userId,
            actorName: actorName,
            action: ActivityAction.Updated,
            targetType: ActivityTargetType.Comment,
            targetId: comment.Id,
            description: $"Updated a comment on task '{task.Title}'",
            changes: new
            {
                CommentId = comment.Id,
                TaskId = task.Id,
                ContentChanged = oldContent != content
            },
            cancellationToken: cancellationToken
        );

        return MapToResponse(comment);
}
    public async Task DeleteAsync(
    Guid projectId,
    Guid taskId,
    Guid commentId,
    Guid userId,
    string actorName,
    CancellationToken cancellationToken)
{
    var (project, task, membership) = await GetContextAsync(
        projectId,
        taskId,
        userId,
        cancellationToken);

    var comment = await GetCommentAsync(
        taskId,
        commentId,
        cancellationToken);

    var isAuthor = comment.UserId == userId;

    var isOwnerOrAdmin =
        membership.Role == ProjectRole.Owner ||
        membership.Role == ProjectRole.Admin;

    if (!isAuthor && !isOwnerOrAdmin)
        throw new CommentForbiddenException();

    // Preserve identifiers before deletion
    var deletedCommentId = comment.Id;
    var deletedTaskId = task.Id;

    _commentRepository.Delete(comment);

    await _commentRepository.SaveChangesAsync(
        cancellationToken);

    // Record activity
    await _activityLogService.RecordAsync(
        projectId: project.Id,
        actorUserId: userId,
        actorName: actorName,
        action: ActivityAction.CommentDeleted,
        targetType: ActivityTargetType.Comment,
        targetId: deletedCommentId,
        description: $"Deleted a comment from task '{task.Title}'",
        changes: new
        {
            CommentId = deletedCommentId,
            TaskId = deletedTaskId
        },
        cancellationToken: cancellationToken
    );
}
    private async Task<(Project Project, TaskItem Task, ProjectMember Membership)>
        GetContextAsync(
            Guid projectId,
            Guid taskId,
            Guid userId,
            CancellationToken cancellationToken){ 
              
        var project = await _commentRepository.GetProjectAsync(
            projectId, cancellationToken)
            ?? throw new ProjectNotFoundException();

        var membership = project.Members.FirstOrDefault(
            m => m.UserId == userId)
            ?? throw new ProjectForbiddenException();

        var task = await _commentRepository.GetTaskAsync(
            projectId, taskId, cancellationToken)
            ?? throw new TaskNotFoundException();

        return (project, task, membership);
    }

    private async Task<Comment> GetCommentAsync(
        Guid taskId,
        Guid commentId,
        CancellationToken cancellationToken)
    {
        return await _commentRepository.GetByIdAsync(
            taskId, commentId, cancellationToken)
            ?? throw new CommentNotFoundException();
    }

    private static CommentResponse MapToResponse(Comment comment){  
        return new CommentResponse
        {
            Id = comment.Id,
            TaskId = comment.TaskId,
            UserId = comment.UserId,
            AuthorName = comment.User.FullName,
            Content = comment.Content,
            CreatedAt = comment.CreatedAt,
            UpdatedAt = comment.UpdatedAt
        };
    }


}
