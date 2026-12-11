using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Calendar;

public sealed class CalendarFilterRequest{

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public Guid? ProjectId { get; set; }

    public StatusTask? Status { get; set; }

    public TaskPriority? Priority { get; set; }

    public Guid? AssignedToId { get; set; }

    public bool MyTasksOnly { get; set; }

    public string? Search { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 50;
}



