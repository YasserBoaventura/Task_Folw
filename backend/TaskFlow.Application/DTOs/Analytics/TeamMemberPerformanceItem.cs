using System;

namespace TaskFlow.Application.DTOs.Analytics;

public sealed class TeamMemberPerformanceItem{

  public Guid UserId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public int TotalAssigned { get; set; }

    public int Completed { get; set; }

    public int Pending { get; set; }

    public int Cancelled { get; set; }

    public int Overdue { get; set; }

    public decimal CompletionRate { get; set; }

}
