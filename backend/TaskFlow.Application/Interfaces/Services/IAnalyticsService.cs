using System;
using TaskFlow.Application.DTOs.Analytics;

namespace TaskFlow.Application.Interfaces.Services;

public interface IAnalyticsService{

 
    Task<DashboardAnalyticsResponse> GetDashboardAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<TaskDistributionResponse> GetTaskDistributionAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<ProductivityAnalyticsResponse> GetProductivityAsync(
        Guid userId,
        DateOnly? from,
        DateOnly? to,
        string interval,
        CancellationToken cancellationToken);

    Task<TeamPerformanceResponse?> GetTeamPerformanceAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken);
}


