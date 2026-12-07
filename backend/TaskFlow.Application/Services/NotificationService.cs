using System;
using Microsoft.Extensions.Logging;
using TaskFlow.Application.DTOs.Notifications;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Application.Services;

public class NotificationService : INotificationService{  
  
    private readonly INotificationRepository _repository;
    private readonly IEmailService _emailService;
    private readonly ILogger<NotificationService> _logger;

 public NotificationService(INotificationRepository repository,IEmailService emailService,
                ILogger<NotificationService> logger)
            {
                _repository = repository;
                _emailService = emailService;
                _logger = logger;
            }

   
public async Task CreateAsync(CreateNotificationRequest request,CancellationToken cancellationToken)
{
    if (request.UserId == Guid.Empty)
        throw new ArgumentException("Utilizador inválido.");

    if (string.IsNullOrWhiteSpace(request.Title))
        throw new ArgumentException("O título é obrigatório.");

    if (string.IsNullOrWhiteSpace(request.Message))
        throw new ArgumentException("A mensagem é obrigatória.");

    var notification = new Notification
    {
        UserId = request.UserId,
        Title = request.Title.Trim(),
        Message = request.Message.Trim(),
        Type = request.Type,
        IsRead = false
    };

        // Guardar notificação na base de dados
        await _repository.AddAsync(notification, cancellationToken);

        if (!request.SendEmail)
            return;

        // Obter email do destinatário
        var recipientEmail = await _repository.GetUserEmailAsync(
            request.UserId,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(recipientEmail))
        {
            _logger.LogWarning(
                "Não foi encontrado email para o utilizador {UserId}",
                request.UserId);

            return;
        }

    // Preparar email
    var subject = $"TaskFlow - {notification.Title}";

    var safeTitle = System.Net.WebUtility.HtmlEncode(notification.Title);
    var safeMessage = System.Net.WebUtility.HtmlEncode(notification.Message);

    var htmlBody = $"""
        <!DOCTYPE html>
        <html>
        <body style="font-family: Arial, sans-serif;">
            <h2>TaskFlow</h2>
            <h3>{safeTitle}</h3>
            <p>{safeMessage}</p>
            <hr />
            <p style="color: gray;">
                Esta é uma notificação automática do TaskFlow.
            </p>
        </body>
        </html>
        """;

    // 4. Enviar email
    try
    {
        await _emailService.SendEmailAsync(
            recipientEmail,
            subject,
            htmlBody,
            cancellationToken);

        _logger.LogInformation(
            "Email enviado para {Email}",
            recipientEmail);
    }
    catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
    {
        _logger.LogError(
            ex,
            "Falha ao enviar email para {Email}",
            recipientEmail);
    }
}

    public async Task<List<NotificationResponse>> GetMyNotificationsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var notifications = await _repository.GetByUserAsync(
            userId,
            cancellationToken);  

        return notifications.Select(n => new NotificationResponse
        {   
            Id = n.Id, 
            Title = n.Title,
            Message = n.Message,
            Type = n.Type.ToString(),
            IsRead = n.IsRead,
            CreatedAt = n.CreatedAt,
            ReadAt = n.ReadAt
        }).ToList();
    }

    public Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken)
    {
        return _repository.GetUnreadCountAsync(
            userId,
            cancellationToken);
    }

    public async Task MarkAsReadAsync(Guid notificationId, Guid userId,CancellationToken cancellationToken)
    {
        var notification = await _repository.GetByIdAsync(
            notificationId,
            cancellationToken);

        if (notification is null || notification.UserId != userId)
            throw new KeyNotFoundException("Notificação não encontrada.");

        if (notification.IsRead)
            return;

        notification.IsRead = true;
        notification.ReadAt = DateTimeOffset.UtcNow;
        notification.UpdatedAt = DateTimeOffset.UtcNow;

        await _repository.SaveChangesAsync(cancellationToken);
    }

    public Task MarkAllAsReadAsync(Guid userId,CancellationToken cancellationToken)
    {
        return _repository.MarkAllAsReadAsync(
            userId,
            cancellationToken);
    }

    public async Task DeleteAsync(Guid notificationId,Guid userId, CancellationToken cancellationToken)
    {
        var notification = await _repository.GetByIdAsync(
            notificationId,
            cancellationToken);

        if (notification is null || notification.UserId != userId)
            throw new KeyNotFoundException("Notificação não encontrada.");

        _repository.Delete(notification);

        await _repository.SaveChangesAsync(cancellationToken);
    }


}
