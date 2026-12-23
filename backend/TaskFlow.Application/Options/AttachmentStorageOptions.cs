using System;

namespace TaskFlow.Application.Options;

public class AttachmentStorageOptions{

    public string StoragePath { get; set; } =
        "App_Data/Attachments";

    public long MaxFileSizeBytes { get; set; } =
        10 * 1024 * 1024;

}
