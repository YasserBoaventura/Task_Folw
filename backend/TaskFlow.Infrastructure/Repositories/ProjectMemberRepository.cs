using System;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Domain.Entites;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Repositories;

public sealed class ProjectMemberRepository: IProjectMemberRepository{

    private readonly ApplicationDbContext _context;

    public ProjectMemberRepository(ApplicationDbContext context){ 
        _context = context;
    }

    public async Task<bool> ExistsAsync(Guid projectId, Guid userId,CancellationToken cancellationToken) {

        return await _context.ProjectMembers
            .AnyAsync(
                m => m.ProjectId == projectId &&
                     m.UserId == userId,
                cancellationToken);
    }

    public async Task AddAsync(ProjectMember member,CancellationToken cancellationToken){ 

        await _context.ProjectMembers.AddAsync(
            member,
            cancellationToken);
    }

    public async Task SaveChangesAsync( CancellationToken cancellationToken){ 
      
        await _context.SaveChangesAsync(cancellationToken); 
    }
}


