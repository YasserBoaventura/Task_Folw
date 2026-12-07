using System;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Application.Interfaces.Repository;

public interface INotificationRepository{

    Task AddAsync(
        Notification notification,
        CancellationToken cancellationToken);

    Task<Notification?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<List<Notification>> GetByUserAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);

    void Delete(Notification notification);

Task MarkAllAsReadAsync(
    Guid userId,
    CancellationToken cancellationToken);

    Task<string?> GetUserEmailAsync(
    Guid userId,
    CancellationToken cancellationToken);
}




