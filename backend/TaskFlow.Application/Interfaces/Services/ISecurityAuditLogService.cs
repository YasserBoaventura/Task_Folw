using System;
using TaskFlow.Application.DTOs.SecurityAuditLog;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.Interfaces.Services;

public interface ISecurityAuditLogService{
    Task RecordAsync(Guid? userId,string? userEmail,
        SecurityEventType eventType,
        string description,
        CancellationToken cancellationToken);

     Task<SecurityAuditLogPageResponse>  GetAllAsync(int page,int pageSize, CancellationToken cancellationToken); 

}

