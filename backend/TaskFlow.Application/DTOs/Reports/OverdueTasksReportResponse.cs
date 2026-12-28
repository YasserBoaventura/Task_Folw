using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Reports;

public class OverdueTasksReportResponse{


    public int TotalOverdue { get; set; }

    public List<OverdueTaskItemResponse> Tasks { get; set; }
        = new();
}

