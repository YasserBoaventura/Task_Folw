using System;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Domain.Entites;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Repositories;

public class NotificationRepository : INotificationRepository{
  
    private readonly ApplicationDbContext _context;

    public NotificationRepository(ApplicationDbContext context){ 
        _context = context;
    }

    public async Task AddAsync(Notification notification,CancellationToken cancellationToken){
        await _context.Notifications.AddAsync(
            notification,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _context.Notifications
            .FirstOrDefaultAsync(
                n => n.Id == id,
                cancellationToken);
    }

    public async Task<List<Notification>> GetByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.Notifications
            .CountAsync(
                n => n.UserId == userId && !n.IsRead,
                cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken){
         await _context.SaveChangesAsync(cancellationToken);
    }

    public void Delete(Notification notification){
        _context.Notifications.Remove(notification);
    }

    public async Task MarkAllAsReadAsync(Guid userId,CancellationToken cancellationToken){

        var notifications = await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;

        foreach (var notification in notifications){

            notification.IsRead = true;
            notification.ReadAt = now; 
            notification.UpdatedAt = now;
        }

     await _context.SaveChangesAsync(cancellationToken);
   
    }
    public async Task<string?> GetUserEmailAsync(Guid userId,CancellationToken cancellationToken)
  {
    return await _context.Users
        .Where(u => u.Id == userId && u.IsActive)
        .Select(u => u.Email)
        .FirstOrDefaultAsync(cancellationToken);
}
}

 