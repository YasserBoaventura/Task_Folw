using System;
using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Application.DTOs.Auth;

public sealed class ConfirmEmailRequest{


    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\d{6}$")]
    public string Code { get; set; } = string.Empty;
}
