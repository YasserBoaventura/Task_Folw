using System;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Application.Interfaces.Repository;

public interface ICommentRepository{


    Task<Project?> GetProjectAsync(Guid projectId,CancellationToken cancellationToken);

    Task<TaskItem?> GetTaskAsync(
        Guid projectId,
        Guid taskId,
        CancellationToken cancellationToken);

    Task<Comment?> GetByIdAsync(   
        Guid taskId,
        Guid commentId,
        CancellationToken cancellationToken);

    Task<List<Comment>> GetByTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken);

    Task AddAsync(
        Comment comment,
        CancellationToken cancellationToken);

    void Delete(Comment comment);

    Task SaveChangesAsync(
        CancellationToken cancellationToken);
}





