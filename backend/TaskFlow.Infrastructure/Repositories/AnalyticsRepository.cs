using System;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.DTOs.Analytics;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Domain.Enums;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Repositories;

public sealed class AnalyticsRepository: IAnalyticsRepository{

    private readonly ApplicationDbContext _context;

    public AnalyticsRepository(ApplicationDbContext context){ 
        _context = context;  
    }

  
    public async Task<DashboardAnalyticsResponse> GetDashboardAsync(
        Guid userId,
        DateOnly today,
        CancellationToken cancellationToken){

        var projectsQuery = _context.ProjectMembers
            .AsNoTracking()
            .Where(pm => pm.UserId == userId)
            .Select(pm => pm.Project)
            .Distinct();

        var totalProjects = await projectsQuery.CountAsync(
            cancellationToken);

        var activeProjects = await projectsQuery
            .CountAsync(p => !p.IsArchived, cancellationToken);

        var archivedProjects = await projectsQuery
            .CountAsync(p => p.IsArchived, cancellationToken);

        var tasksQuery = _context.TaskItems
            .AsNoTracking()
            .Where(t =>
                !t.Project.IsArchived &&
                _context.ProjectMembers.Any(pm =>
                    pm.ProjectId == t.ProjectId &&
                    pm.UserId == userId));

        var statistics = await tasksQuery
            .GroupBy(t => 1)
            .Select(g => new
            {
                Total = g.Count(),

                ToDo = g.Count(t =>
                    t.Status == StatusTask.ToDo),

                InProgress = g.Count(t =>
                    t.Status == StatusTask.InProgress),

                Completed = g.Count(t =>
                    t.Status == StatusTask.Completed),

                Cancelled = g.Count(t =>
                    t.Status == StatusTask.Cancelled),

                Overdue = g.Count(t =>
                    t.DueDate.HasValue &&
                    t.DueDate.Value < today &&
                    t.Status != StatusTask.Completed &&
                    t.Status != StatusTask.Cancelled)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var response = new DashboardAnalyticsResponse
        {
            TotalProjects = totalProjects,
            ActiveProjects = activeProjects,
            ArchivedProjects = archivedProjects,

            TotalTasks = statistics?.Total ?? 0,
            ToDoTasks = statistics?.ToDo ?? 0,
            InProgressTasks = statistics?.InProgress ?? 0,
            CompletedTasks = statistics?.Completed ?? 0,
            CancelledTasks = statistics?.Cancelled ?? 0,
            OverdueTasks = statistics?.Overdue ?? 0
        };

        response.CompletionRate = response.TotalTasks == 0
            ? 0
            : Math.Round(
                (decimal)response.CompletedTasks /
                response.TotalTasks * 100, 2);

        return response;
    }
    public async Task<TaskDistributionResponse> GetTaskDistributionAsync(
        Guid userId,CancellationToken cancellationToken){

        var tasksQuery = _context.TaskItems
            .AsNoTracking()
            .Where(t =>
                !t.Project.IsArchived &&
                _context.ProjectMembers.Any(pm =>
                    pm.ProjectId == t.ProjectId &&
                    pm.UserId == userId));

        var totalTasks = await tasksQuery.CountAsync(cancellationToken);

        var statusGroups = await tasksQuery
            .GroupBy(t => t.Status)
            .Select(g => new
            {
                Status = g.Key,
                Total = g.Count()
            })
            .ToListAsync(cancellationToken);

        var priorityGroups = await tasksQuery
            .GroupBy(t => t.Priority)
            .Select(g => new
            {
                Priority = g.Key,
                Total = g.Count()
            })
            .ToListAsync(cancellationToken);

        var statusDictionary = statusGroups.ToDictionary(
            x => x.Status,
            x => x.Total);

        var priorityDictionary = priorityGroups.ToDictionary(
            x => x.Priority,
            x => x.Total);

        var response = new TaskDistributionResponse
        {
            TotalTasks = totalTasks,

            ByStatus = Enum.GetValues<StatusTask>()
                .Select(status =>
                {
                    var total = statusDictionary.GetValueOrDefault(status);

                    return new TaskStatusDistributionItem
                    {
                        Status = status,
                        Total = total,
                        Percentage = CalculatePercentage(total, totalTasks)
                    };
                })
                .ToList(),

            ByPriority = Enum.GetValues<TaskPriority>()
                .Select(priority =>
                {
                    var total = priorityDictionary.GetValueOrDefault(priority);

                    return new TaskPriorityDistributionItem
                    {
                        Priority = priority,
                        Total = total,
                        Percentage = CalculatePercentage(total, totalTasks)
                    };
                })
                .ToList()
        };

        return response;
    }

  
    public async Task<List<ProductivityPointResponse>> GetProductivityAsync(
        Guid userId,
        DateOnly from,
        DateOnly to,
        bool monthly,
        CancellationToken cancellationToken){

        var start = new DateTimeOffset(
            from.ToDateTime(TimeOnly.MinValue),
            TimeSpan.Zero);

        var endExclusive = new DateTimeOffset(
            to.AddDays(1).ToDateTime(TimeOnly.MinValue),
            TimeSpan.Zero);

        var groupedTasks = await _context.TaskItems
            .AsNoTracking()
            .Where(t =>
                !t.Project.IsArchived &&
                t.Status == StatusTask.Completed &&
                t.CompletedAt.HasValue &&
                t.CompletedAt.Value >= start &&
                t.CompletedAt.Value < endExclusive &&
                _context.ProjectMembers.Any(pm =>
                    pm.ProjectId == t.ProjectId &&
                    pm.UserId == userId))
            .GroupBy(t => new
            {
                Year = t.CompletedAt!.Value.Year,
                Month = t.CompletedAt.Value.Month,
                Day = monthly ? 1 : t.CompletedAt.Value.Day
            })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                g.Key.Day,
                Total = g.Count()
            })
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ThenBy(x => x.Day)
            .ToListAsync(cancellationToken);

        return groupedTasks.Select(x => new ProductivityPointResponse{ 
            Date = new DateOnly(x.Year, x.Month, x.Day),
            CompletedTasks = x.Total
        }).ToList();
    }
    public async Task<TeamPerformanceResponse?> GetTeamPerformanceAsync(Guid projectId,
        DateOnly today, CancellationToken cancellationToken)
    {
        var projectExists = await _context.Projects
            .AsNoTracking()
            .AnyAsync(p => p.Id == projectId, cancellationToken);

        if (!projectExists)
            return null;

        var members = await _context.ProjectMembers
            .AsNoTracking()
            .Where(pm => pm.ProjectId == projectId)
            .Select(pm => new
            {
                pm.UserId,
                pm.User.FullName,
                pm.User.Email
            })
            .ToListAsync(cancellationToken);

        var taskStatistics = await _context.TaskItems
            .AsNoTracking()
            .Where(t =>
                t.ProjectId == projectId &&
                t.AssignedToId.HasValue)
            .GroupBy(t => t.AssignedToId!.Value)
            .Select(g => new{

                UserId = g.Key,

                TotalAssigned = g.Count(),

                Completed = g.Count(t =>
                    t.Status == StatusTask.Completed),

                Pending = g.Count(t =>
                    t.Status == StatusTask.ToDo ||
                    t.Status == StatusTask.InProgress),

                Cancelled = g.Count(t =>
                    t.Status == StatusTask.Cancelled),

                Overdue = g.Count(t =>
                    t.DueDate.HasValue &&
                    t.DueDate.Value < today &&
                    t.Status != StatusTask.Completed &&
                    t.Status != StatusTask.Cancelled)
            })
            .ToListAsync(cancellationToken);

        var statisticsDictionary = taskStatistics.ToDictionary(
            x => x.UserId);

        var memberResults = members.Select(member =>
        {
            statisticsDictionary.TryGetValue(
                member.UserId,
                out var statistics);

            var total = statistics?.TotalAssigned ?? 0;
            var completed = statistics?.Completed ?? 0;

            return new TeamMemberPerformanceItem
            {
                UserId = member.UserId,
                FullName = member.FullName,
                Email = member.Email,

                TotalAssigned = total,
                Completed = completed,
                Pending = statistics?.Pending ?? 0,
                Cancelled = statistics?.Cancelled ?? 0,
                Overdue = statistics?.Overdue ?? 0,

                CompletionRate = CalculatePercentage(
                    completed,
                    total)
            };
        })
        .OrderByDescending(x => x.CompletionRate)
        .ThenBy(x => x.FullName)
        .ToList();

        return new TeamPerformanceResponse
        {
            ProjectId = projectId,
            TotalMembers = members.Count,
            TotalAssignedTasks = memberResults.Sum(x => x.TotalAssigned),
            TotalCompletedTasks = memberResults.Sum(x => x.Completed),
            Members = memberResults
        };
    }

    public Task<bool> IsProjectMemberAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken){

        return _context.ProjectMembers
            .AsNoTracking()
            .AnyAsync(
                pm => pm.ProjectId == projectId &&
                      pm.UserId == userId,
                cancellationToken);
    }

    private static decimal CalculatePercentage(int value, int total)
    {
        if (total == 0)
            return 0;

        return Math.Round((decimal)value / total * 100, 2);
    }
}

