using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Domain.Entites;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Repositories;

public sealed class AttachmentRepository : IAttachmentRepository {
    private readonly ApplicationDbContext _context;

    public AttachmentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Attachment attachment, CancellationToken cancellationToken)
    {
        await _context.Attachments.AddAsync(
            attachment,
            cancellationToken);
    }

    public async Task<Attachment?> GetByIdAsync(
        Guid attachmentId,
        CancellationToken cancellationToken)
    {
        return await _context.Attachments
            .FirstOrDefaultAsync(
                x => x.Id == attachmentId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Attachment>> GetByProjectAsync(
        Guid projectId,
        Guid? taskId,
        CancellationToken cancellationToken)
    {
        return await _context.Attachments
            .AsNoTracking()
            .Where(x =>
                x.ProjectId == projectId &&
                x.TaskId == taskId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public void Delete(Attachment attachment){   
        _context.Attachments.Remove(attachment);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken){   
        await _context.SaveChangesAsync(cancellationToken);
    }
}
