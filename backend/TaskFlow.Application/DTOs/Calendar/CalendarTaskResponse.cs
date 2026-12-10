using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Calendar;

public sealed class CalendarTaskResponse{





    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public StatusTask Status { get; set; }

    public TaskPriority Priority { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? DueDate { get; set; }

    public Guid CreatedById { get; set; }

    public Guid? AssignedToId { get; set; }

    public string? AssignedToName { get; set; }

    public bool IsOverdue { get; set; }

    public bool IsCompleted { get; set; }
}




