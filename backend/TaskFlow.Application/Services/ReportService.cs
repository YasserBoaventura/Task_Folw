using System;
using TaskFlow.Application.DTOs.Reports;
using TaskFlow.Application.Exceptions;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.Application.Services;

public sealed class ReportService :IReportService{

    private readonly IReportRepository _reportRepository;
    private readonly ITaskRepository _taskRepository;

    public ReportService(IReportRepository reportRepository,ITaskRepository taskRepository){
        _reportRepository = reportRepository;
        _taskRepository = taskRepository;
    }

    public async Task<PagedReportResponse<TaskReportResponse>>GetTasksAsync(
            Guid projectId,
            Guid userId,
            TaskReportFilter filter,
            CancellationToken cancellationToken){
        await EnsureProjectAccessAsync(
            projectId, userId, cancellationToken);

        ValidateFilter(filter);

        return await _reportRepository.GetTasksAsync(
            projectId, filter, cancellationToken);
    }

    public async Task<CompletedTasksReportResponse>GetCompletedTasksAsync(
            Guid projectId,
            Guid userId,
            TaskReportFilter filter,
            CancellationToken cancellationToken){
        await EnsureProjectAccessAsync(
            projectId, userId, cancellationToken);

        ValidateFilter(filter);

        return await _reportRepository.GetCompletedTasksAsync(
            projectId, filter, cancellationToken);
    }

    public async Task<OverdueTasksReportResponse>GetOverdueTasksAsync(
            Guid projectId,
            Guid userId,
            TaskReportFilter filter,
            CancellationToken cancellationToken){
              
        await EnsureProjectAccessAsync(
            projectId, userId, cancellationToken);

        ValidateFilter(filter);

        return await _reportRepository.GetOverdueTasksAsync(
            projectId, filter, cancellationToken);
    }

    public async Task<List<MemberPerformanceReportResponse>>GetMemberPerformanceAsync(Guid projectId,
            Guid userId,
            CancellationToken cancellationToken)
    {
        await EnsureProjectAccessAsync(
            projectId, userId, cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return await _reportRepository.GetMemberPerformanceAsync(
            projectId, today, cancellationToken);
    }

    public async Task<ProjectProgressReportResponse>GetProjectProgressAsync(Guid projectId,Guid userId,
      CancellationToken cancellationToken){
        await EnsureProjectAccessAsync(
            projectId, userId, cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return await _reportRepository.GetProjectProgressAsync(
            projectId, today, cancellationToken);
    }

    private async Task EnsureProjectAccessAsync(Guid projectId,Guid userId,CancellationToken cancellationToken)
    {
        var project = await _taskRepository.GetProjectAsync(
            projectId, cancellationToken);

        if (project == null)
            throw new ProjectNotFoundException();

        var isMember = project.Members.Any(
            m => m.UserId == userId);

        if (!isMember)
            throw new ProjectForbiddenException();
    }

    private static void ValidateFilter(TaskReportFilter filter)
    {
        if (filter.Page < 1)
            throw new ArgumentException(
                "A página deve ser maior que zero.");

        if (filter.PageSize < 1 || filter.PageSize > 100)
            throw new ArgumentException(
                "O tamanho da página deve estar entre 1 e 100.");

        if (filter.StartDate.HasValue &&
            filter.EndDate.HasValue &&
            filter.StartDate.Value > filter.EndDate.Value)
        {
            throw new ArgumentException(
                "A data inicial não pode ser posterior à data final.");
        }
    }

}
