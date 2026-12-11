using System;
using TaskFlow.Application.DTOs.Calendar;

namespace TaskFlow.Application.Interfaces.Services;

public interface ICalendarService{

 Task<CalendarTaskPageResponse> GetTasksAsync(Guid userId,CalendarFilterRequest request,
        CancellationToken cancellationToken); 
   

 Task<List<CalendarTaskResponse>> GetUpcomingTasksAsync(Guid userId,int days,CancellationToken cancellationToken); 

   Task<List<CalendarTaskResponse>> GetOverdueTasksAsync(Guid userId, CancellationToken cancellationToken); 
  
     Task<List<CalendarTaskResponse>> GetUnscheduledTasksAsync(Guid userId,Guid? projectId, CancellationToken cancellationToken); 
  
    
  Task<CalendarSummaryResponse> GetSummaryAsync(Guid userId, CalendarFilterRequest request,
        CancellationToken cancellationToken); 
}  
