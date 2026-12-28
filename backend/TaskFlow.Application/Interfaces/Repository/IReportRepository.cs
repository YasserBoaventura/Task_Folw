using System;
using TaskFlow.Application.DTOs.Reports;

namespace TaskFlow.Application.Interfaces.Repository;

public interface IReportRepository{


    Task<PagedReportResponse<TaskReportResponse>> GetTasksAsync(
        Guid projectId,
        TaskReportFilter filter,
        CancellationToken cancellationToken);

    Task<CompletedTasksReportResponse> GetCompletedTasksAsync(
        Guid projectId,
        TaskReportFilter filter,
        CancellationToken cancellationToken);

    Task<OverdueTasksReportResponse> GetOverdueTasksAsync(
        Guid projectId,
        TaskReportFilter filter,
        CancellationToken cancellationToken);

    Task<List<MemberPerformanceReportResponse>> GetMemberPerformanceAsync(
        Guid projectId,
        DateOnly today,
        CancellationToken cancellationToken);

    Task<ProjectProgressReportResponse> GetProjectProgressAsync(
        Guid projectId,
        DateOnly today,
        CancellationToken cancellationToken);


}
