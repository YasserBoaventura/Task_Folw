using System;
using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Application.DTOs.Auth;

public sealed class ResetPasswordRequest{


    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Token { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    [Compare(
        nameof(NewPassword),
        ErrorMessage = "As palavras-passe não coincidem."
    )]
    public string ConfirmPassword { get; set; } = string.Empty;
}


