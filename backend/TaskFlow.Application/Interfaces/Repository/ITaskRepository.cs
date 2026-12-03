using System;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Application.Interfaces.Repository;

public interface ITaskRepository{

    Task<Project?> GetProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken);

    Task<TaskItem?> GetByIdAsync(
        Guid projectId,
        Guid taskId,
        CancellationToken cancellationToken);

    Task<List<TaskItem>> GetByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken);

    Task<int> GetNextPositionAsync(
        Guid projectId,
        CancellationToken cancellationToken);

    Task AddAsync(
        TaskItem task,
        CancellationToken cancellationToken);

    void Delete(TaskItem task);

    Task SaveChangesAsync(
        CancellationToken cancellationToken);
}



