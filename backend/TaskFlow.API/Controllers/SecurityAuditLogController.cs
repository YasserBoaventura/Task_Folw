using System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.DTOs.SecurityAuditLog;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;




[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/security-audit-logs")]
public sealed class SecurityAuditLogController : ControllerBase{ 
    private readonly ISecurityAuditLogService _securityAuditLogService;

    public SecurityAuditLogController(ISecurityAuditLogService securityAuditLogService){  
        _securityAuditLogService = securityAuditLogService;
    }

    [HttpGet]
    [ProducesResponseType(
        typeof(SecurityAuditLogPageResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<SecurityAuditLogPageResponse>>
        GetAll(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
    {
        var logs = await _securityAuditLogService.GetAllAsync(
            page,
            pageSize,
            cancellationToken);

        return Ok(logs);
    }
}


