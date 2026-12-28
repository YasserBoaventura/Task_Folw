using System;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.DTOs.Reports;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Domain.Entites;
using TaskFlow.Domain.Enums;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Repositories;

public  sealed class ReportRepository : IReportRepository{ 

  
    private readonly ApplicationDbContext _context;

    public ReportRepository(ApplicationDbContext context){
        _context = context;
    }
    public async Task<PagedReportResponse<TaskReportResponse>> GetTasksAsync(Guid projectId,
        TaskReportFilter filter,
        CancellationToken cancellationToken){

        var query = BuildTaskQuery(projectId, filter);

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(t => t.Position)
            .ThenByDescending(t => t.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
             .Select(TaskProjection)
            .ToListAsync(cancellationToken); 

        return new PagedReportResponse<TaskReportResponse>
        {
            Items = items,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalItems = totalItems
        };
    }

    public async Task<CompletedTasksReportResponse> GetCompletedTasksAsync(
        Guid projectId,
        TaskReportFilter filter,
        CancellationToken cancellationToken){  
        var completedFilter = new TaskReportFilter{
            Status = filter.Status,
            Priority = filter.Priority,
            AssignedToId = filter.AssignedToId,
            Search = filter.Search,
            Page = filter.Page,
            PageSize = filter.PageSize
        };

        var query = BuildTaskQuery(projectId, completedFilter)
            .Where(t =>
                t.Status == StatusTask.Completed &&
                t.CompletedAt.HasValue);

        if (filter.StartDate.HasValue)
        {
            var start = new DateTimeOffset(
                filter.StartDate.Value.ToDateTime(TimeOnly.MinValue),
                TimeSpan.Zero);

            query = query.Where(t => t.CompletedAt >= start);
        }

        if (filter.EndDate.HasValue)
        {
            var end = new DateTimeOffset(
                filter.EndDate.Value.AddDays(1)
                    .ToDateTime(TimeOnly.MinValue),
                TimeSpan.Zero);

            query = query.Where(t => t.CompletedAt < end);
        }

        var total = await query.CountAsync(cancellationToken);

        var firstCompletion = await query
            .MinAsync(
                t => (DateTimeOffset?)t.CompletedAt,
                cancellationToken);

        var lastCompletion = await query
            .MaxAsync(
                t => t.CompletedAt,
                cancellationToken);

        var tasks = await query
            .OrderByDescending(t => t.CompletedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(TaskProjection)
            .ToListAsync(cancellationToken);

        return new CompletedTasksReportResponse
        {
            TotalCompleted = total,
            FirstCompletion = firstCompletion,
            LastCompletion = lastCompletion,
            Tasks = new PagedReportResponse<TaskReportResponse>
            {
                Items = tasks,
                Page = filter.Page,
                PageSize = filter.PageSize,
                TotalItems = total
            }
        };
    }

    public async Task<OverdueTasksReportResponse> GetOverdueTasksAsync(Guid projectId,
        TaskReportFilter filter,
        CancellationToken cancellationToken){
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var query = BuildTaskQuery(projectId, filter)
            .Where(t =>
                t.DueDate.HasValue &&
                t.DueDate.Value < today &&
                t.Status != StatusTask.Completed &&
                t.Status != StatusTask.Cancelled);

        var total = await query.CountAsync(cancellationToken);

        var tasks = await query
            .OrderBy(t => t.DueDate)
            .Select(t => new OverdueTaskItemResponse
            {
                Id = t.Id,
                Title = t.Title,
                AssignedToName = t.AssignedTo != null
                    ? t.AssignedTo.FullName
                    : null,
                CreatedByName = t.CreatedBy.FullName,
                DueDate = t.DueDate!.Value,
                DaysOverdue = today.DayNumber -
                              t.DueDate!.Value.DayNumber,
                Status = t.Status,
                Priority = t.Priority
            })
            .ToListAsync(cancellationToken);

        return new OverdueTasksReportResponse
        {
            TotalOverdue = total,
            Tasks = tasks
        };
    }


    public async Task<List<MemberPerformanceReportResponse>>
        GetMemberPerformanceAsync(
            Guid projectId,
            DateOnly today,
            CancellationToken cancellationToken)
    {
        var members = await _context.ProjectMembers
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId)
            .Select(m => new
            {
                m.UserId,
                m.User.FullName,
                m.User.Email
            })
            .ToListAsync(cancellationToken);

        var result = await _context.TaskItems
            .AsNoTracking()
            .Where(t => t.ProjectId == projectId &&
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

                Overdue = g.Count(t =>
                    t.DueDate.HasValue &&
                    t.DueDate.Value < today &&
                    t.Status != StatusTask.Completed &&
                    t.Status != StatusTask.Cancelled)
            })
            .ToListAsync(cancellationToken);

        var metrics = result.ToDictionary(x => x.UserId);

        return members.Select(member =>
        {
            metrics.TryGetValue(member.UserId, out var metric);

            var total = metric?.TotalAssigned ?? 0;
            var completed = metric?.Completed ?? 0;

            return new MemberPerformanceReportResponse
            {
                UserId = member.UserId,
                FullName = member.FullName,
                Email = member.Email ?? string.Empty,
                TotalAssigned = total,
                Completed = completed,
                Pending = metric?.Pending ?? 0,
                Overdue = metric?.Overdue ?? 0,
                CompletionRate = total == 0
                    ? 0
                    : Math.Round(
                        completed * 100.0 / total, 2)
            };
        })
        .OrderByDescending(x => x.CompletionRate)
        .ToList();
    }


    public async Task<ProjectProgressReportResponse>
        GetProjectProgressAsync(
            Guid projectId,
            DateOnly today,
            CancellationToken cancellationToken)
    {
        var project = await _context.Projects
            .AsNoTracking()
            .Where(p => p.Id == projectId)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.IsArchived,
                p.StartDate,
                p.DueDate
            })
            .FirstAsync(cancellationToken);

        var tasks = _context.TaskItems
            .AsNoTracking()
            .Where(t => t.ProjectId == projectId);

        var total = await tasks.CountAsync(cancellationToken);

        var completed = await tasks.CountAsync(
            t => t.Status == StatusTask.Completed,
            cancellationToken);

        var todo = await tasks.CountAsync(
            t => t.Status == StatusTask.ToDo,
            cancellationToken);

        var inProgress = await tasks.CountAsync(
            t => t.Status == StatusTask.InProgress,
            cancellationToken);

        var cancelled = await tasks.CountAsync(
            t => t.Status == StatusTask.Cancelled,
            cancellationToken);

        var overdue = await tasks.CountAsync(
            t => t.DueDate.HasValue &&
                 t.DueDate.Value < today &&
                 t.Status != StatusTask.Completed &&
                 t.Status != StatusTask.Cancelled,
            cancellationToken);

        var priorities = await tasks
            .GroupBy(t => t.Priority)
            .Select(g => new PrioritySummaryResponse
            {
                Priority = g.Key,
                Total = g.Count()
            })
            .ToListAsync(cancellationToken);

        return new ProjectProgressReportResponse
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            IsArchived = project.IsArchived,
            StartDate = project.StartDate,
            DueDate = project.DueDate,
            TotalTasks = total,
            CompletedTasks = completed,
            ToDoTasks = todo,
            InProgressTasks = inProgress,
            CancelledTasks = cancelled,
            OverdueTasks = overdue,
            CompletionRate = total == 0
                ? 0
                : Math.Round(completed * 100.0 / total, 2),
            PrioritySummary = priorities
        };
    }


    private IQueryable<TaskItem> BuildTaskQuery(Guid projectId,TaskReportFilter filter)
    {
        var query = _context.TaskItems
            .AsNoTracking()
            .Where(t => t.ProjectId == projectId);

        if (filter.Status.HasValue)
            query = query.Where(t => t.Status == filter.Status.Value);

        if (filter.Priority.HasValue)
            query = query.Where(t => t.Priority == filter.Priority.Value);

        if (filter.AssignedToId.HasValue)
            query = query.Where(t =>
                t.AssignedToId == filter.AssignedToId.Value);

        if (filter.StartDate.HasValue)
            query = query.Where(t =>
                t.CreatedAt >= filter.StartDate.Value
                    .ToDateTime(TimeOnly.MinValue));

        if (filter.EndDate.HasValue)
        {
            var endExclusive = filter.EndDate.Value.AddDays(1)
                .ToDateTime(TimeOnly.MinValue);

            query = query.Where(t => t.CreatedAt < endExclusive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim();

            query = query.Where(t =>
                t.Title.Contains(search));
        }

        return query;
    }

 private static readonly Expression<Func<TaskItem, TaskReportResponse>>
    TaskProjection = t => new TaskReportResponse
    {
        Id = t.Id,
        Title = t.Title,
        Description = t.Description,
        Status = t.Status,
        Priority = t.Priority,
        CreatedById = t.CreatedById,
        CreatedByName = t.CreatedBy.FullName,
        AssignedToId = t.AssignedToId,
        AssignedToName = t.AssignedTo != null
            ? t.AssignedTo.FullName
            : null,
        StartDate = t.StartDate,
        DueDate = t.DueDate,
        CompletedAt = t.CompletedAt,
        CreatedAt = t.CreatedAt,
        UpdatedAt = t.UpdatedAt
    };


}
