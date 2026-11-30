using System;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Application.Interfaces.Repository;

public interface IProjectMemberRepository{ 
 
    Task<bool> ExistsAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken);

    Task AddAsync(
        ProjectMember member,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(
        CancellationToken cancellationToken);


}
