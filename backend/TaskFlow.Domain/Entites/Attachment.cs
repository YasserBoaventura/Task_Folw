using System;
using TaskFlow.Domain.Common;

namespace TaskFlow.Domain.Entites;

public sealed class Attachment: BaseEntity{
   public Guid ProjectId { get; set; }

    public Guid? TaskId { get; set; }

    public Guid UploadedById { get; set; }

    public string UploadedByName { get; set; } = string.Empty;

    public string OriginalFileName { get; set; } = string.Empty;

    public string StoredFileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSize { get; set; }
}
