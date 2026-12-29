using System;
using TaskFlow.Application.DTOs.Analytics;

namespace TaskFlow.Application.Interfaces.Repository;

public interface IAnalyticsRepository{

   Task<DashboardAnalyticsResponse> GetDashboardAsync(
        Guid userId,
        DateOnly today,
        CancellationToken cancellationToken);

    Task<TaskDistributionResponse> GetTaskDistributionAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<List<ProductivityPointResponse>> GetProductivityAsync(
        Guid userId,
        DateOnly from,
        DateOnly to,
        bool monthly,
        CancellationToken cancellationToken);

    Task<TeamPerformanceResponse?> GetTeamPerformanceAsync(
        Guid projectId,
        DateOnly today,
        CancellationToken cancellationToken);

    Task<bool> IsProjectMemberAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken);
}
  



