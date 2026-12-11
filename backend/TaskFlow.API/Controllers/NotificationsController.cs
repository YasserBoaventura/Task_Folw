using System;

namespace TaskFlow.API.Controllers;
 using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.DTOs.Notifications;
using TaskFlow.Application.Interfaces;
using TaskFlow.Application.Interfaces.Services;


[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationsController: ControllerBase{



    private readonly INotificationService _notificationService;

    public NotificationsController(
        INotificationService notificationService){
        _notificationService = notificationService;
    }   

    [HttpGet]
    public async Task<IActionResult> GetMyNotifications( CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();           
        var notifications =
            await _notificationService.GetMyNotificationsAsync(
                userId,
                cancellationToken);

        return Ok(notifications);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken){

        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var count = await _notificationService.GetUnreadCountAsync(
            userId,
            cancellationToken);

        return Ok(new { unreadCount = count });
    }


[HttpPost]
public async Task<IActionResult> Create(
    [FromBody] CreateNotificationRequest request,
    CancellationToken cancellationToken)
{
    await _notificationService.CreateAsync(
        request,
        cancellationToken);

    return Ok(new
    {
        message = "Notificação criada com sucesso."
    });
}
    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        await _notificationService.MarkAsReadAsync(
            id,
            userId,
            cancellationToken);

        return NoContent();
    }

    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken){
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        await _notificationService.MarkAllAsReadAsync(
            userId,
            cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        await _notificationService.DeleteAsync(
            id,
            userId,
            cancellationToken);

        return NoContent();
    }
     private bool TryGetUserId(out Guid userId){
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return Guid.TryParse(userIdValue, out userId);
    }
}


