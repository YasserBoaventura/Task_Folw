using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.DTOs.Reports;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;


[ApiController]
[Authorize]
[Route("api/projects/{projectId:guid}/reports")]
public sealed class ReportsController: ControllerBase{

    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService){
        _reportService = reportService;
    }

    [HttpGet("tasks")]
    public async Task<IActionResult> GetTasks(Guid projectId,[FromQuery] TaskReportFilter filter,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _reportService.GetTasksAsync(
            projectId,
            userId,
            filter,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("completed-tasks")]
    public async Task<IActionResult> GetCompletedTasks(Guid projectId,[FromQuery] TaskReportFilter filter,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _reportService.GetCompletedTasksAsync(
            projectId,
            userId,
            filter,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("overdue-tasks")]
    public async Task<IActionResult> GetOverdueTasks(Guid projectId,[FromQuery] TaskReportFilter filter,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _reportService.GetOverdueTasksAsync(
            projectId,
            userId,
            filter,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("member-performance")]
    public async Task<IActionResult> GetMemberPerformance(Guid projectId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result =
            await _reportService.GetMemberPerformanceAsync(
                projectId,
                userId,
                cancellationToken);

        return Ok(result);
    }

    [HttpGet("progress")]
    public async Task<IActionResult> GetProjectProgress(Guid projectId,CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result =
            await _reportService.GetProjectProgressAsync(
                projectId,
                userId,
                cancellationToken);

        return Ok(result);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var value = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return Guid.TryParse(value, out userId);
    }
}

