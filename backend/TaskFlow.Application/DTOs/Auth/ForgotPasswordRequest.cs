using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Antiforgery;

namespace TaskFlow.Application.DTOs.Auth;

public sealed class ForgotPasswordRequest{


[Required]
[EmailAddress]
  public string email {set; get;} =string.Empty;

}
  