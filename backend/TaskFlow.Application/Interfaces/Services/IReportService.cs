using System;
using TaskFlow.Application.DTOs.Reports;

namespace TaskFlow.Application.Interfaces.Services;

public interface IReportService{

    Task<PagedReportResponse<TaskReportResponse>> GetTasksAsync(
        Guid projectId,
        Guid userId,
        TaskReportFilter filter,
        CancellationToken cancellationToken);

    Task<CompletedTasksReportResponse> GetCompletedTasksAsync(
        Guid projectId,
        Guid userId,
        TaskReportFilter filter,
        CancellationToken cancellationToken);

    Task<OverdueTasksReportResponse> GetOverdueTasksAsync(
        Guid projectId,
        Guid userId,
        TaskReportFilter filter,
        CancellationToken cancellationToken);

    Task<List<MemberPerformanceReportResponse>> GetMemberPerformanceAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<ProjectProgressReportResponse> GetProjectProgressAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken);


}
