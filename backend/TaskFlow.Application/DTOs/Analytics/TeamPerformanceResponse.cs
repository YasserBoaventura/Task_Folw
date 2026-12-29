using System;

namespace TaskFlow.Application.DTOs.Analytics;

public class TeamPerformanceResponse{

      public Guid ProjectId { get; set; }

    public int TotalMembers { get; set; }

    public int TotalAssignedTasks { get; set; }

    public int TotalCompletedTasks { get; set; }

    public List<TeamMemberPerformanceItem> Members { get; set; } = [];

}
