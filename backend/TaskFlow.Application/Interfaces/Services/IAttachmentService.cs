using System;
using TaskFlow.Application.DTOs.Attachments;

namespace TaskFlow.Application.Interfaces.Services;

public interface IAttachmentService{


    Task<AttachmentResponse> UploadAsync(
        Guid projectId,
        Guid? taskId,
        Guid userId,
        string actorName,
        string fileName,
        long fileSize,
        Stream fileStream,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AttachmentResponse>> GetByProjectAsync(
        Guid projectId,
        Guid? taskId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<AttachmentDownloadResult> DownloadAsync(
        Guid attachmentId,
        Guid userId,
        CancellationToken cancellationToken);

    Task DeleteAsync(
        Guid attachmentId,
        Guid userId,
        string actorName, 
        CancellationToken cancellationToken);
}





