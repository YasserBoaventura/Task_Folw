using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Reports;

public sealed class TaskReportFilter{


 public StatusTask? Status { get; set; }

    public TaskPriority? Priority { get; set; }

    public Guid? AssignedToId { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public string? Search { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
