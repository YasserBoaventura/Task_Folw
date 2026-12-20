using System;
using TaskFlow.Application.DTOs.Coments;

namespace TaskFlow.Application.Interfaces.Services;

public interface ICommentService{

    Task<CommentResponse> CreateAsync(Guid projectId,Guid taskId,Guid userId, string actorName,
        CreateCommentRequest request,
        CancellationToken cancellationToken);

    Task<List<CommentResponse>> GetByTaskAsync(
        Guid projectId,
        Guid taskId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<CommentResponse> GetByIdAsync(
        Guid projectId,
        Guid taskId,
        Guid commentId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<CommentResponse> UpdateAsync(
        Guid projectId,
        Guid taskId,
        Guid commentId,
        Guid userId,
        string actorName, 
        UpdateCommentRequest request,
        CancellationToken cancellationToken);

    Task DeleteAsync(
        Guid projectId,
        Guid taskId,
        Guid commentId,
        Guid userId,
        string actorName, 
        CancellationToken cancellationToken);

}
