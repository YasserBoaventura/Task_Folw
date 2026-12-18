using System;
using TaskFlow.Application.DTOs.Tasks;

namespace TaskFlow.Application.Interfaces.Services;

public interface ITaskService{
   
    Task<TaskResponse> CreateAsync(
        Guid projectId,
        Guid userId,
        string actorName,
        CreateTaskRequest request,
        CancellationToken cancellationToken);

    Task<List<TaskResponse>> GetByProjectAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<TaskResponse> GetByIdAsync(
        Guid projectId,
        Guid taskId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<TaskResponse> UpdateAsync(
        Guid projectId,
        Guid taskId,
        Guid userId,
        string actorName,
        UpdateTaskRequest request,
        CancellationToken cancellationToken);

    Task DeleteAsync(
        Guid projectId,
        Guid taskId,
        Guid userId,
        string actorName,
        CancellationToken cancellationToken);

    Task<TaskResponse> UpdateStatusAsync(
        Guid projectId,
        Guid taskId,
        Guid userId,
        string actorName,
        UpdateTaskStatusRequest request,
        CancellationToken cancellationToken);

    Task<TaskResponse> AssignAsync(
        Guid projectId,
        Guid taskId,
        Guid userId,
        string actorName,
        AssignTaskRequest request,
        CancellationToken cancellationToken);
}


