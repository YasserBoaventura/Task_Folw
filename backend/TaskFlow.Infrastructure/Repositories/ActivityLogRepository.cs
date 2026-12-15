using System;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Domain.Entites;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Repositories;

public sealed class ActivityLogRepository : IActivityLogRepository{

 private readonly ApplicationDbContext _context;

    public ActivityLogRepository(ApplicationDbContext context){ 
        _context = context;
    }

    public async Task AddAsync(ActivityLog activityLog,CancellationToken cancellationToken){
        await _context.activityLog.AddAsync(
            activityLog,
            cancellationToken);
    }

    public async Task<IReadOnlyList<ActivityLog>> GetByProjectAsync(Guid projectId,
        int page,
        int pageSize,
        CancellationToken cancellationToken){
        return await _context.activityLog
            .AsNoTracking() 
            .Where(x => x.ProjectId == projectId)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountByProjectAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return await _context.activityLog
            .CountAsync(
                x => x.ProjectId == projectId,
                cancellationToken);
    }

    public async Task<bool> IsUserProjectMemberAsync(Guid projectId,Guid userId, CancellationToken cancellationToken)
    {
        return await _context.ProjectMembers
            .AsNoTracking()
            .AnyAsync(
                x => x.ProjectId == projectId &&
                     x.UserId == userId,
                cancellationToken); 
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

}
