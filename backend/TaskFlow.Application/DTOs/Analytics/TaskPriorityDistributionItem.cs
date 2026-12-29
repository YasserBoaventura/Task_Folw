using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Analytics;

public class TaskPriorityDistributionItem{
    public TaskPriority Priority { get; set; }
    public int Total { get; set; }
    public decimal Percentage { get; set; }

}
