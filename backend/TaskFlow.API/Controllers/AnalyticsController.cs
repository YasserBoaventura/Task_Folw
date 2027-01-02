using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.DTOs.Analytics;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;
[ApiController]
[Authorize]
[Route("api/analytics")]
public sealed class AnalyticsController : ControllerBase{


    private readonly IAnalyticsService _analyticsService;

    public AnalyticsController(IAnalyticsService analyticsService){ 
        _analyticsService = analyticsService;
    }

 
    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardAnalyticsResponse>>GetDashboard(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
 
        var result = await _analyticsService.GetDashboardAsync(
            userId,
            cancellationToken);

        return Ok(result);
    } 


    [HttpGet("tasks-distribution")]
    public async Task<ActionResult<TaskDistributionResponse>>GetTaskDistribution(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _analyticsService.GetTaskDistributionAsync(
            userId,
            cancellationToken);

        return Ok(result); 
    }

    [HttpGet("productivity")] 
    public async Task<ActionResult<ProductivityAnalyticsResponse>>GetProductivity(
            [FromQuery] DateOnly? from,
            [FromQuery] DateOnly? to,
            [FromQuery] string interval = "daily",
            CancellationToken cancellationToken = default){ 
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _analyticsService.GetProductivityAsync(
            userId,
            from,
            to,
            interval,
            cancellationToken);

        return Ok(result);
    }

  
    [HttpGet("~/api/projects/{projectId:guid}/analytics/team-performance")]
    public async Task<ActionResult<TeamPerformanceResponse>>GetTeamPerformance(
            Guid projectId,
            CancellationToken cancellationToken){
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _analyticsService.GetTeamPerformanceAsync(
            projectId,
            userId,
            cancellationToken);

        if (result is null)
            return NotFound();

        return Ok(result);
    }

    private bool TryGetUserId(out Guid userId){  
        userId = Guid.Empty;

        var userIdClaim = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return Guid.TryParse(userIdClaim, out userId);
    }
}

