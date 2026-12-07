using System;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Domain.Entites;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Repositories;
 
public sealed class TaskRepository  :ITaskRepository  {
    private readonly ApplicationDbContext _context;  

    public TaskRepository(ApplicationDbContext context){ 
        _context = context;
    }

    public async Task<Project?> GetProjectAsync(Guid projectId,CancellationToken cancellationToken){
        return await _context.Projects
            .Include(p => p.Members)
            .FirstOrDefaultAsync(
                p => p.Id == projectId,
                cancellationToken);
    }                   

    public async Task<TaskItem?> GetByIdAsync(Guid projectId,Guid taskId, CancellationToken cancellationToken){                        
       
        return await _context.TaskItems
            .FirstOrDefaultAsync(  
                t => t.Id == taskId &&
                     t.ProjectId == projectId,  
                cancellationToken);
    }                                     
    public async Task<List<TaskItem>> GetByProjectAsync(Guid projectId, CancellationToken cancellationToken){ 
        return await _context.TaskItems
            .AsNoTracking()
            .Where(t => t.ProjectId == projectId)
            .OrderBy(t => t.Position)
            .ToListAsync(cancellationToken);
    } 

    public async Task<int> GetNextPositionAsync(
        Guid projectId,
        CancellationToken cancellationToken){  
        var lastPosition = await _context.TaskItems
            .Where(t => t.ProjectId == projectId)
            .Select(t => (int?)t.Position)
            .MaxAsync(cancellationToken);

        return (lastPosition ?? -1) + 1;
    }
 
    public async Task AddAsync(
        TaskItem task,
        CancellationToken cancellationToken){   
        await _context.TaskItems.AddAsync(task, cancellationToken);
    }

    public void Delete(TaskItem task){  
        _context.TaskItems.Remove(task); 
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken){ 
        await _context.SaveChangesAsync(cancellationToken);
    }
}
