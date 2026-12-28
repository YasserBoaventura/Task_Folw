using System;

namespace TaskFlow.Application.DTOs.Reports;

public sealed class ProjectProgressReportResponse{
  
  public Guid ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public bool IsArchived { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? DueDate { get; set; }

    public int TotalTasks { get; set; }

    public int CompletedTasks { get; set; }

    public int ToDoTasks { get; set; }

    public int InProgressTasks { get; set; }

    public int CancelledTasks { get; set; }

    public int OverdueTasks { get; set; }

    public double CompletionRate { get; set; }

    public List<PrioritySummaryResponse> PrioritySummary { get; set; }
        = new();

}
