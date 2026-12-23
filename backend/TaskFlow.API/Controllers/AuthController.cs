using System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.DTOs.Auth;
using TaskFlow.Application.Interfaces;

namespace TaskFlow.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase{

  private readonly  IAuthService _authService; 
   
  public AuthController(IAuthService authService){
    _authService = authService;
   }   

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken){ 
        try{ 
            var response = await _authService.RegisterAsync(request, cancellationToken);

            return Ok(response);
        }
        catch (InvalidOperationException ex){ 
            return BadRequest(new { message = ex.Message });
        }
    } 
      
    [HttpPost("login")]
    [AllowAnonymous]   
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken){
        try{  
            var response = await _authService.LoginAsync(request, cancellationToken);
             return Ok(response);
        } 
        catch (UnauthorizedAccessException ex){
            return Unauthorized(new { message = ex.Message });
        }
    }  

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh(RefreshTokenRequest request, CancellationToken cancellationToken){
        try  {
            var response = await _authService.RefreshAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex){
            return Unauthorized(new { message = ex.Message }); 
        }
    }

    
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request,CancellationToken cancellationToken)
    {
        await _authService.ForgotPasswordAsync(
            request,
            cancellationToken);

        return Ok(new
        {
            message = "Se o email estiver registado, receberás um código de recuperação."
        });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword( ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        try{ 
            await _authService.ResetPasswordAsync(
                request,
                cancellationToken);

            return Ok(new
            {
                message = "Password redefinida com sucesso."
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }

[HttpPost("confirm-email")]
[AllowAnonymous]
public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request,CancellationToken cancellationToken){ 
    try{ 
        await _authService.ConfirmEmailAsync(
            request, cancellationToken);

        return Ok(new
        {
            message = "Email confirmado com sucesso."
        });
    }catch (InvalidOperationException ex){
        return BadRequest(new{ 
            message = ex.Message
        });
    }
}

    [HttpPost("resend-confirmation")]
    [AllowAnonymous]
    public async Task<IActionResult> ResendConfirmation(ResendConfirmationRequest request, CancellationToken cancellationToken){
        
        await _authService.ResendConfirmationAsync(
            request, cancellationToken);

        return Ok(new
        {
            message = "Se a conta existir e ainda não estiver confirmada, receberás um novo código."
        });
    }



    [HttpGet("findAll")]    
    public async Task<IActionResult> findAll(){     
        var list =  await _authService.FindAllAsync(); 
        return Ok(list); 
        }

    [HttpPost("logout")]  
    [Authorize]
    public async Task<IActionResult> Logout(
        RefreshTokenRequest request, CancellationToken cancellationToken){
        await _authService.LogoutAsync(request, cancellationToken);

        return NoContent();
    }
}


 