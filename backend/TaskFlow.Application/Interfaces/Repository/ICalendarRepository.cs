using System;
using TaskFlow.Application.DTOs.Calendar;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Application.Interfaces.Repository;

public interface ICalendarRepository{

    Task<CalendarTaskPageResponse> GetTasksAsync(Guid userId,
        CalendarFilterRequest request,
        CancellationToken cancellationToken);

        

    Task<CalendarSummaryResponse> GetSummaryAsync(Guid userId,CalendarFilterRequest request,
        CancellationToken cancellationToken);

    Task<List<TaskItem>> GetUpcomingTasksAsync(
        Guid userId,
        DateOnly today,
        int days,
        CancellationToken cancellationToken);

    Task<List<TaskItem>> GetOverdueTasksAsync(
        Guid userId,
        DateOnly today,
        CancellationToken cancellationToken);

    Task<List<TaskItem>> GetUnscheduledTasksAsync(
        Guid userId,
        Guid? projectId,
        CancellationToken cancellationToken);
}
