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
    public CommentService(ICommentRepository commentRepository, INotificationService notificationService ){
        _commentRepository = commentRepository;
        _notificationService = notificationService;
    }

    public async Task<CommentResponse> CreateAsync(
        Guid projectId,
        Guid taskId,
        Guid userId,
        CreateCommentRequest request,
        CancellationToken cancellationToken){
        var (project, task, membership) = await GetContextAsync(
            projectId, taskId, userId, cancellationToken);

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
            comment, cancellationToken);

        await _commentRepository.SaveChangesAsync(
            cancellationToken);

        // O nome do autor vem do utilizador autenticado.
        comment.User = membership.User;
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

    public async Task<CommentResponse> UpdateAsync(
        Guid projectId,
        Guid taskId,
        Guid commentId,
        Guid userId,
        UpdateCommentRequest request,
        CancellationToken cancellationToken){
        var (project, task, membership) = await GetContextAsync(
            projectId, taskId, userId, cancellationToken);

        if (project.IsArchived)
            throw new InvalidOperationException(
                "Não é possível editar comentários de um projeto arquivado.");

        var comment = await GetCommentAsync(
            taskId, commentId, cancellationToken);

        if (comment.UserId != userId)
            throw new CommentForbiddenException();

        var content = request.Content?.Trim();

        if (string.IsNullOrWhiteSpace(content))
            throw new InvalidCommentException();

        comment.Content = content;

        await _commentRepository.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(comment);
    }

    public async Task DeleteAsync(
        Guid projectId,
        Guid taskId,
        Guid commentId,
        Guid userId,
        CancellationToken cancellationToken){  
        var (_, _, membership) = await GetContextAsync(
            projectId, taskId, userId, cancellationToken);

        var comment = await GetCommentAsync(
            taskId, commentId, cancellationToken);

        var isAuthor = comment.UserId == userId;

        var isOwnerOrAdmin =
            membership.Role == ProjectRole.Owner ||
            membership.Role == ProjectRole.Admin;

        if (!isAuthor && !isOwnerOrAdmin)
            throw new CommentForbiddenException();

        _commentRepository.Delete(comment);

        await _commentRepository.SaveChangesAsync(
            cancellationToken);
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
