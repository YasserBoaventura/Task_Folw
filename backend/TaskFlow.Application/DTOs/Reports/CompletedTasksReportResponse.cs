using System;

namespace TaskFlow.Application.DTOs.Reports;

public sealed class CompletedTasksReportResponse{

    public int TotalCompleted { get; set; }

    public DateTimeOffset? FirstCompletion { get; set; }

    public DateTimeOffset? LastCompletion { get; set; }

    public PagedReportResponse<TaskReportResponse> Tasks { get; set; }
        = new();
}
