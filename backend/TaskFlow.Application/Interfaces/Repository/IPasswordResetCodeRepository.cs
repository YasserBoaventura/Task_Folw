using System;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Application.Interfaces.Repository;

public interface IPasswordResetCodeRepository{


    Task AddAsync(PasswordResetCode resetCode,CancellationToken cancellationToken);

    Task<PasswordResetCode?> GetLatestAsync(Guid userId, CancellationToken cancellationToken);

    Task InvalidateActiveCodesAsync(Guid userId, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}



