using System;

namespace TaskFlow.Application.DTOs.Analytics;

public sealed class ProductivityAnalyticsResponse{

   public DateOnly From { get; set; }
    public DateOnly To { get; set; }

    public string Interval { get; set; } = string.Empty;

    public int TotalCompletedTasks { get; set; }

    public List<ProductivityPointResponse> Points { get; set; } = [];

}
