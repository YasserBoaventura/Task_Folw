
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.DTOs.Projects;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[ApiController]
[Route("api/projects")]
[Authorize] 
public sealed class ProjectsController : ControllerBase{  
    private readonly IProjectService _projectService;

    public ProjectsController(IProjectService projectService){  
        _projectService = projectService;
    }

    [HttpPost]
    public async Task<ActionResult<ProjectResponse>> Create([FromBody] CreateProjectRequest request, CancellationToken cancellationToken){ 

    if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName)){ 

    return Unauthorized();
}

        var result = await _projectService.CreateAsync(
            userId,
            actorName, 
            request,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            result);
    }

  
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProjectResponse>>> GetMyProjects(
        CancellationToken cancellationToken){ 
        if (!TryGetUserId(out var userId))
            return Unauthorized();
   
        var projects = await _projectService.GetMyProjectsAsync(
            userId,
            cancellationToken);

        return Ok(projects);
    }  

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProjectResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var project = await _projectService.GetByIdAsync(
            id,
            userId,
            cancellationToken);

        return Ok(project);
    }

  

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProjectResponse>> Update(Guid id,
        [FromBody] UpdateProjectRequest request,
        CancellationToken cancellationToken){

    if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName)){ 

    return Unauthorized();
}
        var project = await _projectService.UpdateAsync(
            id,
            userId,
            actorName, 
            request,
            cancellationToken);

        return Ok(project);
    }
   

    [HttpPatch("{id:guid}/archive")]   
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken){  

       if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName)){ 

      return Unauthorized();
   }

        await _projectService.ArchiveAsync(
            id,
            userId,
            actorName, 
            cancellationToken);

        return NoContent();
    }

 [HttpPatch("{id:guid}/unarchive")]          
    public async Task<IActionResult> UnArchive(Guid id, CancellationToken cancellationToken){  

           if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName)){ 

          return Unauthorized();
}

        await _projectService.UnchiveAsync( 
            id,
            userId,
            actorName, 
            cancellationToken);

        return NoContent();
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
