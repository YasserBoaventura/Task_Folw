using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.DTOs.ActivityLogs;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/projects/{projectId:guid}/activity-logs")]
public sealed class ActivityLogController : ControllerBase{ 
    private readonly IActivityLogService _activityLogService;

    public ActivityLogController(IActivityLogService activityLogService){ 
        _activityLogService = activityLogService;
    }

    [HttpGet]
    [ProducesResponseType(
        typeof(ActivityLogPageResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ActivityLogPageResponse>>
        GetProjectActivities(
            Guid projectId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
    {
        var userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        try
        {
            var activities =
                await _activityLogService.GetProjectActivitiesAsync(
                    projectId,
                    userId,
                    page,
                    pageSize,
                    cancellationToken);

            return Ok(activities);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}