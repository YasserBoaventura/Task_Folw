using System;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.DTOs.Calendar;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Domain.Entites;
using TaskFlow.Domain.Enums;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Repositories;

public sealed class CalendarRepository : ICalendarRepository{


    private readonly ApplicationDbContext _context;

    public CalendarRepository(ApplicationDbContext context){
        _context = context;
    }

    public async Task<CalendarTaskPageResponse> GetTasksAsync(Guid userId,CalendarFilterRequest request,
        CancellationToken cancellationToken)
    {
          var query = ApplyFilters(
        _context.TaskItems
            .AsNoTracking()
            .Include(t => t.Project)
            .Include(t => t.AssignedTo)
            .Where(t =>
                t.Project.Members.Any(m => m.UserId == userId) &&
                !t.Project.IsArchived),
                        request,
                    userId);

        query = query.Where(t =>
            (t.StartDate ?? t.DueDate) <= request.EndDate &&
            (t.DueDate ?? t.StartDate) >= request.StartDate &&
            (t.StartDate.HasValue || t.DueDate.HasValue));

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(t => t.StartDate ?? t.DueDate)
            .ThenBy(t => t.DueDate)
            .ThenBy(t => t.Position)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new CalendarTaskPageResponse
        {
            Items = items.Select(t => new CalendarTaskResponse
            {
                Id = t.Id,
                ProjectId = t.ProjectId,
                ProjectName = t.Project.Name,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status,
                Priority = t.Priority,
                StartDate = t.StartDate,
                DueDate = t.DueDate,
                CreatedById = t.CreatedById,
                AssignedToId = t.AssignedToId,
                AssignedToName = t.AssignedTo?.FullName
            }).ToList(),

            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(
                totalCount / (double)request.PageSize)
        };
    }

  
public async Task<CalendarSummaryResponse> GetSummaryAsync(Guid userId,CalendarFilterRequest request,
    CancellationToken cancellationToken)
{
    var today = DateOnly.FromDateTime(DateTime.UtcNow);

    // Tarefas dos projetos a que o utilizador pertence.
    var baseQuery = _context.TaskItems
        .AsNoTracking()
        .Where(t =>
            t.Project.Members.Any(m => m.UserId == userId) &&
            !t.Project.IsArchived);

    // Aplicar os filtros selecionados.
    baseQuery = ApplyFilters(baseQuery, request, userId);

    // Tarefas agendadas que se cruzam com o período selecionado.
    var scheduledQuery = baseQuery.Where(t =>
        (t.StartDate.HasValue || t.DueDate.HasValue) &&
        (t.StartDate ?? t.DueDate) <= request.EndDate &&
        (t.DueDate ?? t.StartDate) >= request.StartDate);

    // Calcular estatísticas diretamente na base de dados.
    var summary = await scheduledQuery
        .GroupBy(t => 1)
        .Select(g => new CalendarSummaryResponse
        {
            TotalTasks = g.Count(),

            CompletedTasks = g.Count(t =>
                t.Status == StatusTask.Completed),

            PendingTasks = g.Count(t =>
                t.Status != StatusTask.Completed &&
                t.Status != StatusTask.Cancelled),

            OverdueTasks = g.Count(t =>
                t.DueDate.HasValue &&
                t.DueDate.Value < today &&
                t.Status != StatusTask.Completed &&
                t.Status != StatusTask.Cancelled),

            HighPriorityTasks = g.Count(t =>
                t.Priority == TaskPriority.High ||
                t.Priority == TaskPriority.Urgent)
        })
        .FirstOrDefaultAsync(cancellationToken);

    // Contar tarefas sem datas, independentemente do período.
    var unscheduledTasks = await baseQuery
        .CountAsync(t =>
            !t.StartDate.HasValue &&
            !t.DueDate.HasValue,
            cancellationToken);

    summary ??= new CalendarSummaryResponse();

    summary.UnscheduledTasks = unscheduledTasks;

    return summary;
}


    public async Task<List<TaskItem>> GetUpcomingTasksAsync(Guid userId,DateOnly today,int days,
        CancellationToken cancellationToken)
    {
        var endDate = today.AddDays(days);

        return await _context.TaskItems
            .AsNoTracking()
            .Include(t => t.Project)
            .Include(t => t.AssignedTo)
            .Where(t =>
                t.Project.Members.Any(m => m.UserId == userId) &&
                !t.Project.IsArchived &&
                t.DueDate.HasValue &&
                t.DueDate.Value >= today &&
                t.DueDate.Value <= endDate &&
                t.Status != StatusTask.Completed &&
                t.Status != StatusTask.Cancelled)
            .OrderBy(t => t.DueDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<TaskItem>> GetOverdueTasksAsync(Guid userId, DateOnly today,
        CancellationToken cancellationToken)
    {
        return await _context.TaskItems 
            .AsNoTracking()
            .Include(t => t.Project)
            .Include(t => t.AssignedTo)
            .Where(t =>
                t.Project.Members.Any(m => m.UserId == userId) &&
                !t.Project.IsArchived &&
                t.DueDate.HasValue &&
                t.DueDate.Value < today &&
                t.Status != StatusTask.Completed &&
                t.Status != StatusTask.Cancelled)
            .OrderBy(t => t.DueDate)
            .ToListAsync(cancellationToken);
    }   

    public async Task<List<TaskItem>> GetUnscheduledTasksAsync(Guid userId, Guid? projectId,
        CancellationToken cancellationToken)
    {
        var query = _context.TaskItems
            .AsNoTracking()
            .Include(t => t.Project)
            .Include(t => t.AssignedTo)
            .Where(t =>
                t.Project.Members.Any(m => m.UserId == userId) &&
                !t.Project.IsArchived &&
                !t.StartDate.HasValue &&
                !t.DueDate.HasValue);

        if (projectId.HasValue)
        {
            query = query.Where(t =>
                t.ProjectId == projectId.Value);
        }

        return await query
            .OrderBy(t => t.Position)
            .ToListAsync(cancellationToken);
    }

   
private static IQueryable<TaskItem> ApplyFilters(IQueryable<TaskItem> query,CalendarFilterRequest request,Guid userId)
{
    if (request.ProjectId.HasValue)
        query = query.Where(t =>
            t.ProjectId == request.ProjectId.Value);

    if (request.Status.HasValue)
        query = query.Where(t =>
            t.Status == request.Status.Value);

    if (request.Priority.HasValue)
        query = query.Where(t =>
            t.Priority == request.Priority.Value);

    if (request.AssignedToId.HasValue)
        query = query.Where(t =>
            t.AssignedToId == request.AssignedToId.Value);

    if (request.MyTasksOnly)
        query = query.Where(t =>
            t.AssignedToId == userId);

    if (!string.IsNullOrWhiteSpace(request.Search))
    {
        var search = request.Search.Trim();

        query = query.Where(t =>
            t.Title.Contains(search));
    }

    return query;
}

}
