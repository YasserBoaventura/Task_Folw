using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.DTOs.Projects.Members;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;
[ApiController]
[Route("api/projects/{projectId:guid}/members")]
[Authorize] 
public sealed class ProjectMemberController: ControllerBase{

    private readonly IProjectMemberService _projectMemberService;

      public ProjectMemberController(
          IProjectMemberService projectMemberService){ 
          _projectMemberService = projectMemberService;
      }

    [HttpPost] 
    public async Task<ActionResult<ProjectMemberResponse>> AddMember(Guid projectId,[FromBody] AddProjectMemberRequest request,
       CancellationToken cancellationToken) {

        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();
   
        var member = await _projectMemberService.AddMemberAsync(
            projectId,
            userId,
            request, 
            cancellationToken);

        return Ok(member);
    }
}



