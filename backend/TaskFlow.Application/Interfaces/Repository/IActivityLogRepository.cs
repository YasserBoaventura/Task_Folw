using System;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Application.Interfaces.Repository;

public interface IActivityLogRepository{
   
Task AddAsync(ActivityLog activityLog,CancellationToken cancellationToken);

    Task<IReadOnlyList<ActivityLog>> GetByProjectAsync(Guid projectId, int page, int pageSize,
        CancellationToken cancellationToken);

    Task<int> CountByProjectAsync(Guid projectId, CancellationToken cancellationToken);

    Task<bool> IsUserProjectMemberAsync(Guid projectId,Guid userId, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}


