using System;
using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Application.DTOs.Auth;

public sealed class ResendConfirmationRequest{
   
   [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

}
