using System;

namespace TaskFlow.Application.DTOs.Reports;

public sealed class MemberPerformanceReportResponse{

    public Guid UserId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public int TotalAssigned { get; set; }

    public int Completed { get; set; }

    public int Pending { get; set; }

    public int Overdue { get; set; }

    public double CompletionRate { get; set; }


}
