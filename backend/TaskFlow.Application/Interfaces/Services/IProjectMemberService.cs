using System;
using TaskFlow.Application.DTOs.Projects.Members;

namespace TaskFlow.Application.Interfaces.Services;

public interface IProjectMemberService{

   Task<ProjectMemberResponse> AddMemberAsync(
        Guid projectId,
        Guid requesterId,
        AddProjectMemberRequest request,
        CancellationToken cancellationToken);
}
 