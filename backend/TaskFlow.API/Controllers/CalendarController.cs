using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TaskFlow.Application.DTOs.Calendar;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Enums;

namespace TaskFlow.API.Controllers;

[ApiController]
[Route("api/calendar")]
[Authorize]
public sealed class CalendarController : ControllerBase{ 
    private readonly ICalendarService _calendarService;

    public CalendarController(ICalendarService calendarService){
        _calendarService = calendarService;
    }
    [HttpGet("tasks")]
    public async Task<IActionResult> GetTasks([FromQuery] CalendarFilterRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        var result = await _calendarService.GetTasksAsync(
            userId.Value,
            request,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("daily")]
    public async Task<IActionResult> GetDaily([FromQuery] DateOnly date, [FromQuery] CalendarFilterRequest filters,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        var request = CreateDateRangeRequest(
            date,
            date,
            filters);

        var result = await _calendarService.GetTasksAsync(
            userId.Value,
            request,
            cancellationToken);

        return Ok(result);
    } 


    [HttpGet("weekly")]
    public async Task<IActionResult> GetWeekly([FromQuery] DateOnly date, [FromQuery] CalendarFilterRequest filters,
        CancellationToken cancellationToken){

        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        var startDate = date.AddDays(
            -((int)date.DayOfWeek + 6) % 7);

        var endDate = startDate.AddDays(6);

        var request = CreateDateRangeRequest(
            startDate,
            endDate,
            filters);

        var result = await _calendarService.GetTasksAsync(
            userId.Value,
            request,
            cancellationToken);

        return Ok(result);
    }


    [HttpGet("monthly")]
    public async Task<IActionResult> GetMonthly([FromQuery] int year, [FromQuery] int month,
        [FromQuery] CalendarFilterRequest filters,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        if (year < 1 || year > 9999 || month < 1 || month > 12)
            return BadRequest("Ano ou mês inválido.");

        var startDate = new DateOnly(year, month, 1);
        var endDate = startDate.AddMonths(1).AddDays(-1);

        var request = CreateDateRangeRequest(
            startDate,
            endDate,
            filters); 

        var result = await _calendarService.GetTasksAsync(
            userId.Value,
            request,
            cancellationToken);

        return Ok(result);
    }


    [HttpGet("upcoming")]
    public async Task<IActionResult> GetUpcoming(
        [FromQuery] int days = 7,
        CancellationToken cancellationToken = default){

        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        var result = await _calendarService.GetUpcomingTasksAsync(
            userId.Value,
            days,
            cancellationToken);

        return Ok(result);
    }


    [HttpGet("overdue")]
    public async Task<IActionResult> GetOverdue(CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        var result = await _calendarService.GetOverdueTasksAsync(
            userId.Value,
            cancellationToken);

        return Ok(result);
    }


   [HttpGet("unscheduled")]
    public async Task<IActionResult> GetUnscheduled([FromQuery] Guid? projectId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        var result = await _calendarService.GetUnscheduledTasksAsync(
            userId.Value,
            projectId,
            cancellationToken);

        return Ok(result);
    }

 

[HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] CalendarFilterRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        var result = await _calendarService.GetSummaryAsync(
            userId.Value,
            request,
            cancellationToken);

        return Ok(result);
    }

    // GET USER ID FROM JWT
    private Guid? GetUserId(){ 
        var userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (Guid.TryParse(userId, out var parsedUserId))
            return parsedUserId;

        return null;
    }
    
    private static CalendarFilterRequest CreateDateRangeRequest(DateOnly startDate,DateOnly endDate,
        CalendarFilterRequest filters){

        return new CalendarFilterRequest
        {
            StartDate = startDate,
            EndDate = endDate,
            ProjectId = filters.ProjectId,
            Status = filters.Status,
            Priority = filters.Priority,
            AssignedToId = filters.AssignedToId,
            MyTasksOnly = filters.MyTasksOnly,
            Search = filters.Search,
            Page = filters.Page,
            PageSize = filters.PageSize
        };
    }
}


