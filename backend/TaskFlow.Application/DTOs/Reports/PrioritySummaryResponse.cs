using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Reports;

public sealed class PrioritySummaryResponse{

 public TaskPriority Priority { get; set; }

    public int Total { get; set; }
}
