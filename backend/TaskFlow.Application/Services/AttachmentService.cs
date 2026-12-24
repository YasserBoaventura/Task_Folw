using System;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaskFlow.Application.DTOs.Attachments;
using TaskFlow.Application.Exceptions;
using TaskFlow.Application.Exceptions.Attachments;
using TaskFlow.Application.Exceptions.Tasks;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Options;
using TaskFlow.Domain.Entites;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.Services;

public sealed class AttachmentService : IAttachmentService{

  private readonly IAttachmentRepository _attachmentRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly ITaskRepository _taskRepository;
    private readonly IFileStorageService _fileStorageService;
    private readonly IActivityLogService _activityLogService;
    private readonly AttachmentStorageOptions _options;
    private readonly ILogger<AttachmentService> _logger;

    private static readonly Dictionary<string, string> AllowedFiles =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg"
        };

    public AttachmentService(
        IAttachmentRepository attachmentRepository,
        IProjectRepository projectRepository,
        ITaskRepository taskRepository,
        IFileStorageService fileStorageService,
        IActivityLogService activityLogService,
        IOptions<AttachmentStorageOptions> options,
        ILogger<AttachmentService> logger){
        _attachmentRepository = attachmentRepository;
        _projectRepository = projectRepository;
        _taskRepository = taskRepository;
        _fileStorageService = fileStorageService;
        _activityLogService = activityLogService;
        _options = options.Value;
        _logger = logger;
    }
    public async Task<AttachmentResponse> UploadAsync(
        Guid projectId,
        Guid? taskId,
        Guid userId,
        string actorName,
        string fileName,
        long fileSize,
        Stream fileStream,
        CancellationToken cancellationToken)
    {
        var (project, membership) = await GetProjectContextAsync(
            projectId,
            userId,
            cancellationToken);

        if (project.IsArchived)
            throw new InvalidOperationException(
                "Não é possível adicionar anexos a um projeto arquivado.");

        if (string.IsNullOrWhiteSpace(actorName))
            throw new ArgumentException(
                "O nome do utilizador é obrigatório.");

        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException(
                "O nome do ficheiro é obrigatório.");

        fileName = Path.GetFileName(fileName).Trim();

        if (fileName.Length > 255)
            throw new ArgumentException(
                "O nome do ficheiro não pode ultrapassar 255 caracteres.");

        if (fileSize <= 0)
            throw new InvalidOperationException(
                "O ficheiro está vazio.");

        if (fileSize > _options.MaxFileSizeBytes)
            throw new InvalidOperationException(
                "O ficheiro ultrapassa o tamanho máximo permitido.");

        if (taskId.HasValue)
        {
            var task = await _taskRepository.GetByIdAsync(
                projectId,
                taskId.Value,
                cancellationToken);

            if (task is null)
                throw new TaskNotFoundException();
        }

        var extension = Path.GetExtension(fileName)
            .ToLowerInvariant();

        if (!AllowedFiles.TryGetValue(
            extension,
            out var contentType))
        {
            throw new InvalidOperationException(
                "Formato não permitido. Utiliza PDF, PNG ou JPG.");
        }
        await ValidateFileSignatureAsync(
            fileStream,
            extension,
            cancellationToken);

        if (fileStream.CanSeek)
            fileStream.Position = 0;

      
        var storedFileName =
            await _fileStorageService.SaveAsync(
                fileStream,
                extension,
                cancellationToken);

        var attachment = new Attachment
        {
            ProjectId = project.Id,
            TaskId = taskId,
            UploadedById = userId,
            UploadedByName = actorName.Trim(),
            OriginalFileName = fileName,
            StoredFileName = storedFileName,
            ContentType = contentType,
            FileSize = fileSize
        };

        try
        {
            await _attachmentRepository.AddAsync(
                attachment,
                cancellationToken);

            await _attachmentRepository.SaveChangesAsync(
                cancellationToken);
        }
        catch{ 
            // Remove physical file if database operation fails.
            await _fileStorageService.DeleteAsync(
                storedFileName,
                CancellationToken.None);

            throw;
        }

        await _activityLogService.RecordAsync(
            projectId: project.Id,
            actorUserId: userId,
            actorName: actorName,
            action: ActivityAction.AttachmentUploaded,
            targetType: ActivityTargetType.Attachment,
            targetId: attachment.Id,
            description: $"Uploaded file '{attachment.OriginalFileName}'",
            changes: new
      {
                attachment.OriginalFileName,
                attachment.ContentType,
                attachment.FileSize,
                attachment.TaskId
            },
            cancellationToken: cancellationToken
        );

        _logger.LogInformation(
            "Attachment {AttachmentId} uploaded by {UserId} to project {ProjectId}",
            attachment.Id,
            userId,
            project.Id);

        return MapToResponse(attachment);
    }

    public async Task<IReadOnlyList<AttachmentResponse>> GetByProjectAsync(
        Guid projectId,
        Guid? taskId,
        Guid userId,
        CancellationToken cancellationToken){ 

        await GetProjectContextAsync(
            projectId,
            userId,
            cancellationToken);

        if (taskId.HasValue){ 
            var task = await _taskRepository.GetByIdAsync(
                projectId,
                taskId.Value,
                cancellationToken);

            if (task is null)
                throw new TaskNotFoundException();
        }
    
        var attachments =
            await _attachmentRepository.GetByProjectAsync(
                projectId,
                taskId,
                cancellationToken);

        return attachments
            .Select(MapToResponse)
            .ToList();
    }


    public async Task<AttachmentDownloadResult> DownloadAsync(Guid attachmentId,
        Guid userId,CancellationToken cancellationToken)
    {
        var attachment =
            await _attachmentRepository.GetByIdAsync(
                attachmentId,
                cancellationToken)
            ?? throw new AttachmentNotFoundException();

        // Only project members may download.
        await GetProjectContextAsync(
            attachment.ProjectId,
            userId,
            cancellationToken);

        var stream = await _fileStorageService.OpenReadAsync(
            attachment.StoredFileName,
            cancellationToken);

        return new AttachmentDownloadResult
        {
            Content = stream,
            FileName = attachment.OriginalFileName,
            ContentType = attachment.ContentType
        };
    }
    public async Task DeleteAsync(Guid attachmentId,Guid userId,string actorName, CancellationToken cancellationToken){ 
        var attachment =
            await _attachmentRepository.GetByIdAsync(
                attachmentId,
                cancellationToken)
            ?? throw new AttachmentNotFoundException();

        var (project, membership) =   
            await GetProjectContextAsync(
                attachment.ProjectId,
                userId,
                cancellationToken);

        if (project.IsArchived)
            throw new InvalidOperationException(
                "Não é possível eliminar anexos de um projeto arquivado.");

        var isUploader = attachment.UploadedById == userId;

        var isOwnerOrAdmin =
            membership.Role == ProjectRole.Owner ||
            membership.Role == ProjectRole.Admin;

        if (!isUploader && !isOwnerOrAdmin){
            throw new ProjectForbiddenException();
        }

        var attachmentIdSnapshot = attachment.Id;
        var projectIdSnapshot = attachment.ProjectId;
        var fileNameSnapshot = attachment.OriginalFileName;
        var storageKey = attachment.StoredFileName;

        // Remove database metadata first.
        _attachmentRepository.Delete(attachment);

        await _attachmentRepository.SaveChangesAsync(
            cancellationToken);

        // Remove physical file.
        try{ 
            await _fileStorageService.DeleteAsync(
                storageKey,
                cancellationToken);
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException)
        {
            // The database record is already deleted.
           
            _logger.LogError(
                ex,
                "Could not delete physical attachment {AttachmentId}",
                attachmentIdSnapshot);
        }

        await _activityLogService.RecordAsync(
            projectId: projectIdSnapshot,
            actorUserId: userId,
            actorName: actorName, 
            action: ActivityAction.AttachmentDeleted,
            targetType: ActivityTargetType.Attachment,
            targetId: attachmentIdSnapshot,
            description: $"Deleted file '{fileNameSnapshot}'",
            changes: new
            {
                FileName = fileNameSnapshot,
                AttachmentId = attachmentIdSnapshot
            },
            cancellationToken: cancellationToken
        );
    }

    
    // PROJECT ACCESS
    private async Task<(Project Project, ProjectMember Membership)>
        GetProjectContextAsync(
            Guid projectId,
            Guid userId,
            CancellationToken cancellationToken){ 
        var project = await _projectRepository.GetByIdAsync(
            projectId,
            cancellationToken)
            ?? throw new ProjectNotFoundException();

        var membership = project.Members.FirstOrDefault(
            x => x.UserId == userId)
            ?? throw new ProjectForbiddenException();

        return (project, membership);
    }


    private static async Task ValidateFileSignatureAsync(Stream fileStream,string extension,CancellationToken cancellationToken)
    {
        if (!fileStream.CanRead || !fileStream.CanSeek)
        {
            throw new InvalidOperationException(
                "Não foi possível validar o ficheiro recebido.");
        }

        var originalPosition = fileStream.Position;

        try
        {
            var header = new byte[8];

            var bytesRead = await fileStream.ReadAsync(
                header.AsMemory(),
                cancellationToken);

            var valid = extension switch{ 
                ".pdf" =>
                    bytesRead >= 5 &&
                    header.AsSpan(0, 5)
                        .SequenceEqual("%PDF-"u8),

                ".png" =>
                    bytesRead >= 8 &&
                    header.AsSpan(0, 8).SequenceEqual(
                        new byte[]
                        {
                            0x89, 0x50, 0x4E, 0x47,
                            0x0D, 0x0A, 0x1A, 0x0A
                        }),

                ".jpg" or ".jpeg" =>
                    bytesRead >= 3 &&
                    header[0] == 0xFF &&
                    header[1] == 0xD8 &&
                    header[2] == 0xFF,

                _ => false
            };

            if (!valid)
            {
                throw new InvalidOperationException(
                    "O conteúdo do ficheiro não corresponde à extensão indicada.");
            }
        }
        finally
        {
            fileStream.Position = originalPosition;
        }
    }

    private static AttachmentResponse MapToResponse(Attachment attachment){
        return new AttachmentResponse{ 
            Id = attachment.Id,
            ProjectId = attachment.ProjectId,
            TaskId = attachment.TaskId,
            UploadedById = attachment.UploadedById,
            UploadedByName = attachment.UploadedByName,
            OriginalFileName = attachment.OriginalFileName,
            ContentType = attachment.ContentType,
            FileSize = attachment.FileSize,
            CreatedAt = attachment.CreatedAt
        };
    }
}
