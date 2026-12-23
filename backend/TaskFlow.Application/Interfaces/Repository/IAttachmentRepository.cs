
using System;
using TaskFlow.Domain.Entites;



namespace TaskFlow.Application.Interfaces.Repository;

public interface IAttachmentRepository{



    Task AddAsync(Attachment attachment,CancellationToken cancellationToken);
   

    Task<Attachment?> GetByIdAsync(Guid attachmentId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Attachment>> GetByProjectAsync(Guid projectId,Guid? taskId,
        CancellationToken cancellationToken);

    void Delete(Attachment attachment);

    Task SaveChangesAsync(
        CancellationToken cancellationToken);


        
}

