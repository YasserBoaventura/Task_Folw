using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.DTOs.Coments;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[ApiController]
[Route("api/projects/{projectId:guid}/tasks/{taskId:guid}/comments")]
[Authorize]
public sealed class CommentController : ControllerBase{

    private readonly ICommentService _commentService;

    public CommentController(ICommentService commentService){ 
        _commentService = commentService;
    }


    [HttpPost]
    public async Task<ActionResult<CommentResponse>> Create(Guid projectId,
        Guid taskId,
        [FromBody] CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
       if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName)){ 

             return Unauthorized();
}

        var comment = await _commentService.CreateAsync(
            projectId,
            taskId,
            userId,
            actorName, 
            request,
            cancellationToken);

        return Ok(comment);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CommentResponse>>> GetByTask(
        Guid projectId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var comments = await _commentService.GetByTaskAsync(
            projectId,
            taskId,
            userId,
            cancellationToken);

        return Ok(comments);
    }

    [HttpGet("{commentId:guid}")]
    public async Task<ActionResult<CommentResponse>> GetById(
        Guid projectId,
        Guid taskId,
        Guid commentId,
        CancellationToken cancellationToken){  

        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var comment = await _commentService.GetByIdAsync(
            projectId,
            taskId,
            commentId,
            userId,
            cancellationToken);

        return Ok(comment);
    }

    [HttpPut("{commentId:guid}")]
    public async Task<ActionResult<CommentResponse>> Update(
        Guid projectId,
        Guid taskId,
        Guid commentId,
        [FromBody] UpdateCommentRequest request,
        CancellationToken cancellationToken){
 if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName)){ 

             return Unauthorized();
}

        var comment = await _commentService.UpdateAsync(
            projectId,
            taskId,
            commentId,
            userId,
            actorName,
            request,
            cancellationToken);

        return Ok(comment);
    }

    [HttpDelete("{commentId:guid}")]
    public async Task<IActionResult> Delete(Guid projectId, Guid taskId, Guid commentId,
        CancellationToken cancellationToken)
    {
       if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName)){ 

             return Unauthorized();
}
        await _commentService.DeleteAsync(
            projectId,
            taskId,
            commentId,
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


