using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Analytics;

public sealed class TaskStatusDistributionItem{

   public StatusTask Status { get; set; }
    public int Total { get; set; }
    public decimal Percentage { get; set; }

}
