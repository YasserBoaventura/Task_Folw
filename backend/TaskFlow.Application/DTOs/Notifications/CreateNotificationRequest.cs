using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Notifications;

public class CreateNotificationRequest{
  
      public Guid UserId { get; set; }
      public string Title { get; set; } = string.Empty;
      public string Message { get; set; } = string.Empty;
      public NotificationType Type { get; set; }
      public bool SendEmail { get; set; } = true;

}
