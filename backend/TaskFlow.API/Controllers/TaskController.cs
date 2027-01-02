using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;



[ApiController]
[Route("api/projects/{projectId:guid}/tasks")]
[Authorize]
public sealed class TasksController : ControllerBase{  
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService){  
        _taskService = taskService;
    }
      

    [HttpPost]
    public async Task<ActionResult<TaskResponse>> Create(Guid projectId,[FromBody] CreateTaskRequest request,
         CancellationToken cancellationToken){

            if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName)){ 

            return Unauthorized();
        }

        var task = await _taskService.CreateAsync(
            projectId,
            userId,
            actorName,
            request,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { projectId, id = task.Id },
            task);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TaskResponse>>> GetByProject(Guid projectId,CancellationToken cancellationToken){  
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var tasks = await _taskService.GetByProjectAsync(
            projectId,
            userId,
            cancellationToken);

        return Ok(tasks);
    }
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TaskResponse>> GetById(
        Guid projectId,
        Guid id,
        CancellationToken cancellationToken){ 
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var task = await _taskService.GetByIdAsync(
            projectId,
            id,
            userId,
            cancellationToken);
        return Ok(task);
    }
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TaskResponse>> Update(Guid projectId,Guid id, [FromBody] UpdateTaskRequest request,
        CancellationToken cancellationToken){     
         if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName)){ 

          return Unauthorized();
}
        var task = await _taskService.UpdateAsync(
            projectId,
            id,
            userId,
            actorName, 
            request,
            cancellationToken);

        return Ok(task);
    }  

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid projectId,Guid id, CancellationToken cancellationToken){
          
          if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName)){ 

        return Unauthorized();
}

        await _taskService.DeleteAsync(
            projectId,
            id,
            userId,
            actorName,  
            cancellationToken);

        return NoContent();
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<TaskResponse>> UpdateStatus(
        Guid projectId,
        Guid id,
        [FromBody] UpdateTaskStatusRequest request,
        CancellationToken cancellationToken){ 

       if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName)){ 

            return Unauthorized();
        }

        var task = await _taskService.UpdateStatusAsync(
            projectId,
            id,
            userId,
            actorName, 
            request,
            cancellationToken);

        return Ok(task);
    }

    [HttpPatch("{id:guid}/assignee")]
    public async Task<ActionResult<TaskResponse>> Assign(Guid projectId,Guid id, [FromBody] AssignTaskRequest request,
        CancellationToken cancellationToken){
      if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName)){ 

    return Unauthorized();
}
        var task = await _taskService.AssignAsync(
            projectId,
            id,
            userId,
            actorName, 
            request,
            cancellationToken);

        return Ok(task);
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
