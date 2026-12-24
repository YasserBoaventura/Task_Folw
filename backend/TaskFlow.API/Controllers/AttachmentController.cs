using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.DTOs.Attachments;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class AttachmentController : ControllerBase
{
    private readonly IAttachmentService _attachmentService;

    public AttachmentController(IAttachmentService attachmentService){
        _attachmentService = attachmentService;
    }


    [HttpPost("projects/{projectId:guid}/attachments")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    [RequestFormLimits(
        MultipartBodyLengthLimit = 11 * 1024 * 1024)]
    [ProducesResponseType(typeof(AttachmentResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<AttachmentResponse>> Upload(
        Guid projectId,
        [FromQuery] Guid? taskId,
        [FromForm(Name = "file")] IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId) ||
            !TryGetUserName(out var actorName))
        {
            return Unauthorized();
        }

        if (file is null || file.Length == 0){  
            return BadRequest(new
            {
                message = "Seleciona um ficheiro válido."
            });
        }

        await using var stream = file.OpenReadStream();

        var result = await _attachmentService.UploadAsync(
            projectId,
            taskId,
            userId,
            actorName,
            file.FileName,
            file.Length,
            stream,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetByProject),
            new { projectId, taskId },
            result);
    }

 
    [HttpGet("projects/{projectId:guid}/attachments")]
    [ProducesResponseType(
        typeof(IReadOnlyList<AttachmentResponse>),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AttachmentResponse>>>
        GetByProject(
            Guid projectId,
            [FromQuery] Guid? taskId,
            CancellationToken cancellationToken){ 
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var attachments =
            await _attachmentService.GetByProjectAsync(
                projectId,
                taskId,
                userId,
                cancellationToken);

        return Ok(attachments);
    }

 
    [HttpGet("attachments/{attachmentId:guid}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Download(Guid attachmentId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _attachmentService.DownloadAsync(
            attachmentId,
            userId,
            cancellationToken);

        return File(
            result.Content,
            result.ContentType,
            result.FileName);
    }


    [HttpDelete("attachments/{attachmentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid attachmentId,CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId) || !TryGetUserName(out var actorName))
        {
            return Unauthorized();
        }

        await _attachmentService.DeleteAsync(
            attachmentId,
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