using System;
using TaskFlow.Application.DTOs.Analytics;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.Application.Services;

public sealed class AnalyticsService  : IAnalyticsService{
    private readonly IAnalyticsRepository _analyticsRepository;

    public AnalyticsService(IAnalyticsRepository analyticsRepository){
        _analyticsRepository = analyticsRepository;
    }

    // DASHBOARD
    public Task<DashboardAnalyticsResponse> GetDashboardAsync(Guid userId,CancellationToken cancellationToken)
    {
        EnsureValidUser(userId);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return _analyticsRepository.GetDashboardAsync(
            userId,
            today,
            cancellationToken);
    }

  
    public Task<TaskDistributionResponse> GetTaskDistributionAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        EnsureValidUser(userId);

        return _analyticsRepository.GetTaskDistributionAsync(
            userId,
            cancellationToken);
    }

      public async Task<ProductivityAnalyticsResponse> GetProductivityAsync(
        Guid userId,
        DateOnly? from,
        DateOnly? to,
        string interval,
        CancellationToken cancellationToken){

        EnsureValidUser(userId);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var endDate = to ?? today;
        var startDate = from ?? endDate.AddDays(-29);

        interval = interval.Trim().ToLowerInvariant();

        if (interval != "daily" && interval != "monthly")
        {
            throw new ArgumentException(
                "O intervalo deve ser 'daily' ou 'monthly'.");
        }

        if (startDate > endDate){
            throw new ArgumentException(
                "A data inicial não pode ser superior à data final.");
        }

        if (endDate > today){
            throw new ArgumentException(
                "A data final não pode estar no futuro.");
        }

        if (interval == "daily" && endDate.DayNumber - startDate.DayNumber > 89){
            throw new ArgumentException(
                "O intervalo diário não pode ultrapassar 90 dias.");
        }

        var monthDifference =
            (endDate.Year - startDate.Year) * 12 +
            endDate.Month - startDate.Month;

        if (interval == "monthly" && monthDifference > 23){ 
            throw new ArgumentException(
                "O intervalo mensal não pode ultrapassar 24 meses.");
        }

        var monthly = interval == "monthly";

        var databasePoints = await _analyticsRepository.GetProductivityAsync(
            userId,
            startDate,
            endDate,
            monthly,
            cancellationToken);

        var pointsDictionary = databasePoints.ToDictionary(
            x => x.Date,
            x => x.CompletedTasks);

        var points = new List<ProductivityPointResponse>();

        if (monthly){
            var currentMonth = new DateOnly(
                startDate.Year,
                startDate.Month,
                1);

            var lastMonth = new DateOnly(
                endDate.Year,
                endDate.Month,
                1);

            while (currentMonth <= lastMonth)
            {
                points.Add(new ProductivityPointResponse
                {
                    Date = currentMonth,
                    CompletedTasks = pointsDictionary.GetValueOrDefault(
                        currentMonth)
                });

                currentMonth = currentMonth.AddMonths(1);
            }
        }
        else{
            var currentDate = startDate;

            while (currentDate <= endDate)
            {
                points.Add(new ProductivityPointResponse
                {
                    Date = currentDate,
                    CompletedTasks = pointsDictionary.GetValueOrDefault(
                        currentDate)
                });

                currentDate = currentDate.AddDays(1);
            }
        }

        return new ProductivityAnalyticsResponse{

            From = startDate,
            To = endDate,
            Interval = interval,
            TotalCompletedTasks = points.Sum(x => x.CompletedTasks),
            Points = points
        };
    }

    public async Task<TeamPerformanceResponse?> GetTeamPerformanceAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken){ 
        EnsureValidUser(userId);

        if (projectId == Guid.Empty)
            throw new ArgumentException("ProjectId inválido.");

        var isMember = await _analyticsRepository.IsProjectMemberAsync(
            projectId,
            userId,
            cancellationToken);

        if (!isMember)
            return null;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return await _analyticsRepository.GetTeamPerformanceAsync(
            projectId,
            today,
            cancellationToken);
    }

    private static void EnsureValidUser(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("UserId inválido.");
    }


}
