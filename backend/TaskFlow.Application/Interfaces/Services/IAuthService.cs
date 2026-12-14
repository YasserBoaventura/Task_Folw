using System;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.DTOs.Auth;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Application.Interfaces;

public interface IAuthService{

 
 Task<RegisterResponse> RegisterAsync(RegisterRequest request,CancellationToken cancellationToken);

    Task<AuthResponse> LoginAsync(LoginRequest request);

    Task<AuthResponse> RefreshAsync(RefreshTokenRequest request);

    Task LogoutAsync(RefreshTokenRequest request);


    Task<List<ApplicationUser>> FindAllAsync(); 

    Task ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken
    );

    Task ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken
    );
Task ConfirmEmailAsync(
    ConfirmEmailRequest request,
    CancellationToken cancellationToken);

Task ResendConfirmationAsync(
    ResendConfirmationRequest request,
    CancellationToken cancellationToken);
}
