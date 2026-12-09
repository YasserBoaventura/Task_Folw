using System;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Domain.Entites;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Repositories;

public sealed class CommentRepository : ICommentRepository{


    private readonly ApplicationDbContext _context;

    public CommentRepository(ApplicationDbContext context){

        _context = context;
    }

    public async Task<Project?> GetProjectAsync(Guid projectId, CancellationToken cancellationToken){

        return await _context.Projects
            .Include(p => p.Members)
                .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(
                p => p.Id == projectId,
                cancellationToken);
    }

    public async Task<TaskItem?> GetTaskAsync(Guid projectId,Guid taskId,CancellationToken cancellationToken){
        return await _context.TaskItems
            .FirstOrDefaultAsync(
                t => t.Id == taskId &&
                     t.ProjectId == projectId,
                cancellationToken);
    }

    public async Task<Comment?> GetByIdAsync(
        Guid taskId,
        Guid commentId,
        CancellationToken cancellationToken)
    {
        return await _context.Comments
            .Include(c => c.User)
            .FirstOrDefaultAsync(
                c => c.Id == commentId &&
                     c.TaskId == taskId,
                cancellationToken); 
    }

    public async Task<List<Comment>> GetByTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        return await _context.Comments
            .AsNoTracking()
            .Include(c => c.User)
            .Where(c => c.TaskId == taskId)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        Comment comment,
        CancellationToken cancellationToken){  
        await _context.Comments.AddAsync(
            comment, cancellationToken);
    }

    public void Delete(Comment comment){  
        _context.Comments.Remove(comment);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

}
