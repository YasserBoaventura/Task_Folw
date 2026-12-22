using System;
using TaskFlow.Application.DTOs.SecurityAuditLog;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Entites;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.Services;

public sealed class SecurityAuditLogService: ISecurityAuditLogService {
    private readonly ISecurityAuditLogRepository _repository;

    public SecurityAuditLogService(ISecurityAuditLogRepository repository){ 
        _repository = repository;
    }

    public async Task RecordAsync(Guid? userId,string? userEmail,
        SecurityEventType eventType,
        string description,
        CancellationToken cancellationToken){ 

        var auditLog = new SecurityAuditLog{
            UserId = userId,
            UserEmail = userEmail?.Trim(),
            EventType = eventType,
            Description = description
        };

        await _repository.AddAsync(
            auditLog,
            cancellationToken);

        await _repository.SaveChangesAsync(
            cancellationToken);
    }



public async Task<SecurityAuditLogPageResponse> GetAllAsync(int page,int pageSize, CancellationToken cancellationToken)
{
    if (page < 1)
        page = 1;

    pageSize = Math.Clamp(pageSize, 1, 100);

    var skip = (page - 1) * pageSize;

    var logs = await _repository.GetAllAsync(
        skip,
        pageSize,
        cancellationToken);

    var totalCount = await _repository.CountAsync(
        cancellationToken);

    var items = logs.Select(x =>
        new SecurityAuditLogResponse
        {
            Id = x.Id,
            UserId = x.UserId,
            UserEmail = x.UserEmail,
            EventType = x.EventType,
            Description = x.Description,
            CreatedAt = x.CreatedAt
        }).ToList();

    return new SecurityAuditLogPageResponse{
        Items = items,
        Page = page,
        PageSize = pageSize,
        TotalCount = totalCount
    };
}
}