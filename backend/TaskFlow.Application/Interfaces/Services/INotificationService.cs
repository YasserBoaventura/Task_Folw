using System;
using TaskFlow.Application.DTOs.Notifications;

namespace TaskFlow.Application.Interfaces.Services;

public interface INotificationService{
  
    Task CreateAsync(
        CreateNotificationRequest request,
        CancellationToken cancellationToken);

    Task<List<NotificationResponse>> GetMyNotificationsAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task MarkAsReadAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken cancellationToken);

    Task MarkAllAsReadAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task DeleteAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken cancellationToken);


}
