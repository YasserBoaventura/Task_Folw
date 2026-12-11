using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Calendar;

public sealed class CalendarSummaryResponse{



    public int TotalTasks { get; set; }

    public int CompletedTasks { get; set; }

    public int PendingTasks { get; set; }

    public int OverdueTasks { get; set; }

    public int UnscheduledTasks { get; set; }

    public int HighPriorityTasks { get; set; }
}
