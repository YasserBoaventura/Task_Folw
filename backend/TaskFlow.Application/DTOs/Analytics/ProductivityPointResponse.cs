using System;

namespace TaskFlow.Application.DTOs.Analytics;

public sealed class ProductivityPointResponse{
  public DateOnly Date { get; set; }
    public int CompletedTasks { get; set; }

}
