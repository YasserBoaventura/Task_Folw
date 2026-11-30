using System;
using System.ComponentModel.DataAnnotations;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Projects.Members;

public sealed class AddProjectMemberRequest{

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public ProjectRole Role { get; set; } = ProjectRole.Member;

}
