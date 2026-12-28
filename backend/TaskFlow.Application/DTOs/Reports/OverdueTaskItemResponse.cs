using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Reports;

public sealed class OverdueTaskItemResponse{



     public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? AssignedToName { get; set; }

    public string? CreatedByName { get; set; }

    public DateOnly DueDate { get; set; }

    public int DaysOverdue { get; set; }

    public StatusTask Status { get; set; }

    public TaskPriority Priority { get; set; }
}




