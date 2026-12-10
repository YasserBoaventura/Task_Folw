
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

using TaskFlow.Application.DTOs.Calendar;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Entites;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.Services;

public class CalendarService {
    private readonly ICalendarRepository _calendarRepository;

    public CalendarService(ICalendarRepository calendarRepository){ 
        _calendarRepository = calendarRepository;
    }
 

    public async Task<CalendarTaskPageResponse> GetTasksAsync(Guid userId,CalendarFilterRequest request,
        CancellationToken cancellationToken)
    {
        ValidateUserId(userId);
        ValidateDateRange(request);
        ValidatePagination(request);
        ValidateFilters(request);

        var result = await _calendarRepository.GetTasksAsync(
            userId,
            request,
            cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        foreach (var task in result.Items)
        {
            task.IsCompleted = task.Status == StatusTask.Completed;

            task.IsOverdue =
                task.DueDate.HasValue &&
                task.DueDate.Value < today &&
                !task.IsCompleted &&
                task.Status != StatusTask.Cancelled;
        }

        return result;
    }

    public async Task<List<CalendarTaskResponse>> GetUpcomingTasksAsync(Guid userId,int days,CancellationToken cancellationToken)
    {
        ValidateUserId(userId);

        if (days < 1 || days > 90)
        {
            throw new ArgumentException(
                "O intervalo deve estar entre 1 e 90 dias.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var tasks = await _calendarRepository.GetUpcomingTasksAsync(
            userId,
            today,
            days,
            cancellationToken);

        return tasks
            .Select(task => MapToResponse(task, today))
            .ToList();
    }


    public async Task<List<CalendarTaskResponse>> GetOverdueTasksAsync(Guid userId,
        CancellationToken cancellationToken)
    {  
        ValidateUserId(userId);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var tasks = await _calendarRepository.GetOverdueTasksAsync(
            userId,
            today,
            cancellationToken);

        return tasks
            .Select(task => MapToResponse(task, today))
            .ToList();
    }

 
    public async Task<List<CalendarTaskResponse>> GetUnscheduledTasksAsync(Guid userId,Guid? projectId,
        CancellationToken cancellationToken)
    {
        ValidateUserId(userId);

        if (projectId.HasValue && projectId.Value == Guid.Empty)
        {
            throw new ArgumentException(
                "O identificador do projeto é inválido.");
        }

        var tasks = await _calendarRepository.GetUnscheduledTasksAsync(
            userId,
            projectId,
            cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return tasks
            .Select(task => MapToResponse(task, today))
            .ToList();
    }

    // GET CALENDAR SUMMARY
  public async Task<CalendarSummaryResponse> GetSummaryAsync(Guid userId, CalendarFilterRequest request,
        CancellationToken cancellationToken)
    {
        ValidateUserId(userId);
        ValidateDateRange(request);
        ValidateFilters(request);

        return await _calendarRepository.GetSummaryAsync(
            userId,
            request,
            cancellationToken);
    }
    private static CalendarTaskResponse MapToResponse( TaskItem task,DateOnly today){

        var isCompleted = task.Status == StatusTask.Completed;

        var isOverdue =
            task.DueDate.HasValue &&
            task.DueDate.Value < today &&
            !isCompleted &&
            task.Status != StatusTask.Cancelled;

        return new CalendarTaskResponse
        {
            Id = task.Id,
            ProjectId = task.ProjectId,
            ProjectName = task.Project.Name,
            Title = task.Title,
            Description = task.Description,
            Status = task.Status,
            Priority = task.Priority,
            StartDate = task.StartDate,
            DueDate = task.DueDate,
            CreatedById = task.CreatedById,
            AssignedToId = task.AssignedToId,
            AssignedToName = task.AssignedTo?.FullName,
            IsOverdue = isOverdue,
            IsCompleted = isCompleted
        };
    }

 

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "Utilizador inválido.");
        }
    }

    private static void ValidateDateRange( CalendarFilterRequest request)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (request.StartDate == default)
        {
            throw new ArgumentException(
                "A data inicial é obrigatória.");
        }

        if (request.EndDate == default)
        {
            throw new ArgumentException(
                "A data final é obrigatória.");
        }

        if (request.StartDate > request.EndDate)
        {
            throw new ArgumentException(
                "A data inicial não pode ser posterior à data final.");
        }

        var totalDays =
            request.EndDate.DayNumber - request.StartDate.DayNumber;

        if (totalDays > 366)
        {
            throw new ArgumentException(
                "O intervalo de datas não pode ultrapassar 366 dias.");
        }
    }


    private static void ValidatePagination(CalendarFilterRequest request)
    { 
        if (request.Page < 1)
        {
            throw new ArgumentException(
                "A página deve ser maior ou igual a 1.");
        }

        if (request.PageSize < 1 || request.PageSize > 100)
        {
            throw new ArgumentException(
                "O tamanho da página deve estar entre 1 e 100.");
        }
    }

    private static void ValidateFilters(CalendarFilterRequest request)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (request.ProjectId.HasValue &&
            request.ProjectId.Value == Guid.Empty)
        {
            throw new ArgumentException(
                "O identificador do projeto é inválido.");
        }

        if (request.AssignedToId.HasValue &&
            request.AssignedToId.Value == Guid.Empty)
        {
            throw new ArgumentException(
                "O identificador do responsável é inválido.");
        }

        if (request.Search?.Length > 150)
        {
            throw new ArgumentException(
                "A pesquisa não pode ultrapassar 150 caracteres.");
        }

        if (request.Status.HasValue &&
            !Enum.IsDefined(typeof(StatusTask), request.Status.Value))
        {
            throw new ArgumentException(
                "Estado da tarefa inválido.");
        }

        if (request.Priority.HasValue &&
            !Enum.IsDefined(typeof(TaskPriority), request.Priority.Value))
        {
            throw new ArgumentException(
                "Prioridade inválida.");
        }
    }
}
