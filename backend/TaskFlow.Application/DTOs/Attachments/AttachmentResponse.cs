using System;

namespace TaskFlow.Application.DTOs.Attachments;

public sealed class AttachmentResponse{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Guid? TaskId { get; set; }

    public Guid UploadedById { get; set; }

    public string UploadedByName { get; set; } = string.Empty;

    public string OriginalFileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSize { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

}
