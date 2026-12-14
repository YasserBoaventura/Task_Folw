using System;
using TaskFlow.Domain.Entites;
namespace TaskFlow.Application.Interfaces.Repository;

public interface IEmailConfirmationCodeRepository{

   Task AddAsync(EmailConfirmationCode code, CancellationToken cancellationToken);

    Task<EmailConfirmationCode?> GetLatestAsync(Guid userId, CancellationToken cancellationToken);

    Task InvalidateActiveCodesAsync(Guid userId, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}



