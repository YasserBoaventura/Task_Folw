using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.SecurityAuditLog;

public sealed class SecurityAuditLogPageResponse{

 public IReadOnlyList<SecurityAuditLogResponse> Items { get; set; }
        = new List<SecurityAuditLogResponse>();

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages => PageSize == 0
        ? 0
        : (int)Math.Ceiling((double)TotalCount / PageSize);
}
