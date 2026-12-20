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

      public ProjectMemberController(IProjectMemberService projectMemberService){ 
          _projectMemberService = projectMemberService;
      } 
 
    [HttpPost] 
    public async Task<ActionResult<ProjectMemberResponse>> AddMember(Guid projectId,[FromBody] AddProjectMemberRequest request,
       CancellationToken cancellationToken) {
    if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName)){ 

    return Unauthorized();
}
   
        var member = await _projectMemberService.AddMemberAsync(
            projectId,
            userId,
            actorName, 
            request, 
            cancellationToken);

        return Ok(member);
    }


    
    private bool TryGetUserId(out Guid userId){  
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return Guid.TryParse(userIdValue, out userId);
    }
   private bool TryGetUserName(out string userName){
        var userNameValue = User.FindFirstValue(
            ClaimTypes.Name);

        userName = userNameValue?.Trim() ?? string.Empty;

        return !string.IsNullOrWhiteSpace(userName);
}
}



