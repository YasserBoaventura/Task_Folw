using System;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Domain.Entites;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Repositories;

public sealed  class SecurityAuditLogRepository: ISecurityAuditLogRepository{  

   private readonly ApplicationDbContext _context;

    public SecurityAuditLogRepository(ApplicationDbContext context){ 
        _context = context;
    }

    public async Task AddAsync(SecurityAuditLog auditLog,CancellationToken cancellationToken){
        await _context.SecurityAuditLogs.AddAsync(
            auditLog,
            cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken){
        await _context.SaveChangesAsync(cancellationToken);
    }


    public async Task<IReadOnlyList<SecurityAuditLog>> GetAllAsync(int skip,int take,CancellationToken cancellationToken){  
    return await _context.SecurityAuditLogs
        .AsNoTracking()
        .OrderByDescending(x => x.CreatedAt)
        .Skip(skip)
        .Take(take)
        .ToListAsync(cancellationToken);
}

public async Task<int> CountAsync(CancellationToken cancellationToken){
    return await _context.SecurityAuditLogs
        .CountAsync(cancellationToken);
}

}
