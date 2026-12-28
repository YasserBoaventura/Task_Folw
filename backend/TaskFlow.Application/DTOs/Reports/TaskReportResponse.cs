using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Reports;

public sealed class TaskReportResponse{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public StatusTask Status { get; set; }

    public TaskPriority Priority { get; set; }

    public Guid CreatedById { get; set; }

    public string CreatedByName { get; set; } = string.Empty;

    public Guid? AssignedToId { get; set; }

    public string? AssignedToName { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? DueDate { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
}


