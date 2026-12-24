using System;

namespace TaskFlow.Application.DTOs.Attachments;

public sealed class AttachmentDownloadResult{

    public Stream Content { get; set; } = Stream.Null;

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;
}

