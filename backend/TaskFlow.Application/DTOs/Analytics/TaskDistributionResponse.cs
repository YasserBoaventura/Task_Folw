using System;

namespace TaskFlow.Application.DTOs.Analytics;

public sealed class TaskDistributionResponse{

    public int TotalTasks { get; set; }

    public List<TaskStatusDistributionItem> ByStatus { get; set; } = [];

    public List<TaskPriorityDistributionItem> ByPriority { get; set; } = [];

}
