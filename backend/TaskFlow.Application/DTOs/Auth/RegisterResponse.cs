using System;

namespace TaskFlow.Application.DTOs.Auth;

public sealed class RegisterResponse{

    public string Message { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
