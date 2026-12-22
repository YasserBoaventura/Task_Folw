using System;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Application.Interfaces.Repository;

public interface ISecurityAuditLogRepository{

    Task AddAsync(SecurityAuditLog auditLog, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);


 Task<IReadOnlyList<SecurityAuditLog>> GetAllAsync(
        int skip,
        int take,
        CancellationToken cancellationToken);

    Task<int> CountAsync(
        CancellationToken cancellationToken);

}
