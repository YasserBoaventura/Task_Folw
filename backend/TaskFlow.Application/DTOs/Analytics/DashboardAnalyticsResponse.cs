using System;

namespace TaskFlow.Application.DTOs.Analytics;

public sealed  class DashboardAnalyticsResponse{

   public int TotalProjects { get; set; }
    public int ActiveProjects { get; set; }
    public int ArchivedProjects { get; set; }

    public int TotalTasks { get; set; }
    public int ToDoTasks { get; set; }
    public int InProgressTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int CancelledTasks { get; set; }
    public int OverdueTasks { get; set; }

    public decimal CompletionRate { get; set; }

}
