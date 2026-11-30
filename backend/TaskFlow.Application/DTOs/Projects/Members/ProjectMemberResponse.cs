using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Projects.Members;

public sealed class ProjectMemberResponse{
 
    public Guid UserId { get; set; }
 
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public ProjectRole Role { get; set; }

    public DateTimeOffset JoinedAt { get; set; }

}
