using System;
using TaskFlow.Application.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace TaskFlow.Application.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TaskFlow.Application.DTOs.Auth;
using TaskFlow.Application.DTOs.Notifications;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Options;
using TaskFlow.Domain.Entites;
using TaskFlow.Domain.Enums;

public sealed class AuthService : IAuthService{  
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly INotificationService _notificationService; 
    private readonly JwtOptions _jwtOptions;
    private readonly IEmailService _emailService;  
    private readonly ILogger<AuthService> _logger;
     private readonly IPasswordResetCodeRepository _passwordResetCodeRepository;
     private readonly PasswordResetOptions _passwordResetOptions;

     private readonly IActivityLogService _activityLogService; 
 
     private readonly   IEmailConfirmationCodeRepository _emailConfirmationRepository; 

     private readonly ISecurityAuditLogService _securityAuditLogService;

public AuthService(UserManager<ApplicationUser> userManager,
IRefreshTokenRepository refreshTokenRepository, INotificationService   notificationService,
    IPasswordResetCodeRepository passwordResetCodeRepository,
    IEmailConfirmationCodeRepository emailConfirmationRepository,
    IActivityLogService activityLogService,
    ISecurityAuditLogService securityAuditLogService, 
    IOptions<PasswordResetOptions> passwordResetOptions,
    IOptions<JwtOptions> jwtOptions,
    IEmailService emailService){ 
    _userManager = userManager;
    _refreshTokenRepository = refreshTokenRepository;
    _jwtOptions = jwtOptions.Value;
    _notificationService = notificationService;
    _passwordResetCodeRepository = passwordResetCodeRepository;
    _emailConfirmationRepository = emailConfirmationRepository;
    _passwordResetOptions = passwordResetOptions.Value;
    _emailService = emailService;
    _activityLogService = activityLogService; 
    _securityAuditLogService = securityAuditLogService; 
}


 public async Task<RegisterResponse> RegisterAsync(RegisterRequest request,CancellationToken cancellationToken){ 
    var email = request.Email.Trim();

    var existingUser = await _userManager.FindByEmailAsync(email);

    if (existingUser != null)
        throw new InvalidOperationException(
            "Já existe uma conta com este email.");

    var user = new ApplicationUser{ 
        UserName = email,
        Email = email,
        FullName = request.FullName.Trim(),
        IsActive = true,
        EmailConfirmed = false 
    };

    var result = await _userManager.CreateAsync(user, request.Password);

    if (!result.Succeeded)
    {
        var errors = string.Join(
            "; ",
            result.Errors.Select(x => x.Description));

        throw new InvalidOperationException(errors);
    }

    await RecordSecurityEventAsync(
    user.Id,
    user.Email,
    SecurityEventType.AccountRegistered,
    "User registered a new account.",
    cancellationToken);

    // Send email confirmation code
    await SendConfirmationCodeAsync(user, cancellationToken);

    // Send welcome notification
    await NotifyUserAsync(
        user.Id,
        "Bem-vindo ao TaskFlow!",
        $"Olá {user.FullName}, a tua conta foi criada com sucesso. " +
        "Confirma o teu email para começares a utilizar o TaskFlow!",
        NotificationType.Welcome,
        cancellationToken
    );

    return new RegisterResponse{ 
        Email = email,
        Message = "Conta criada com sucesso. Verifica o teu email para obteres o código de confirmação."
    };
}

    public async Task<AuthResponse> LoginAsync(LoginRequest request,CancellationToken cancellationToken){
    var email = request.Email.Trim();
    var user = await _userManager.FindByEmailAsync(email);

    if (user == null){ 
        await RecordSecurityEventAsync(
            null,
            email,
            SecurityEventType.LoginFailed,
            "Failed login attempt: invalid credentials.",
            cancellationToken);

        throw new UnauthorizedAccessException(
            "Email ou password inválidos.");
    }

    if (await _userManager.IsLockedOutAsync(user)){  
        await RecordSecurityEventAsync(
            user.Id,
            email,
            SecurityEventType.LoginFailed,
            "Login attempt blocked: account locked out.",
            cancellationToken);

        throw new UnauthorizedAccessException(
            "Conta temporariamente bloqueada. Tenta novamente mais tarde.");
    }

    if (!user.IsActive){
        await RecordSecurityEventAsync(
            user.Id,
            email,
            SecurityEventType.LoginFailed,
            "Login attempt blocked: account inactive.",
            cancellationToken);

        throw new UnauthorizedAccessException(
            "Esta conta encontra-se desativada.");
    }

    if (!user.EmailConfirmed){ 
        await RecordSecurityEventAsync(
            user.Id,
            email,
            SecurityEventType.LoginFailed,
            "Login attempt blocked: email not confirmed.",
            cancellationToken);

        throw new UnauthorizedAccessException(
            "Deves confirmar o teu email antes de iniciar sessão.");
    }

    var passwordValid = await _userManager.CheckPasswordAsync(
        user,
        request.Password);

    if (!passwordValid)
    {
        await _userManager.AccessFailedAsync(user);

        await RecordSecurityEventAsync(
            user.Id,
            email,
            SecurityEventType.LoginFailed,
            "Failed login attempt: invalid password.",
            cancellationToken);

        throw new UnauthorizedAccessException(
            "Email ou password inválidos.");
    }

        await _userManager.ResetAccessFailedCountAsync(user);

        var response = await CreateAuthResponseAsync(user);

        await RecordSecurityEventAsync(
            user.Id,
            email,
            SecurityEventType.LoginSucceeded,
            "User logged in successfully.",
            cancellationToken);

        return response;
    }

    public Task<List<ApplicationUser>> FindAllAsync(){ 
        return Task.FromResult(_userManager.Users.ToList());
    }
   public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request,CancellationToken cancellationToken){
    var now = DateTimeOffset.UtcNow;
    var tokenHash = HashToken(request.RefreshToken);

    var storedToken =
        await _refreshTokenRepository.GetByTokenHashAsync(tokenHash);

    if (storedToken  is null)
    {
        throw new UnauthorizedAccessException(
            "Refresh Token inválido ou expirado.");
    }

    // Deteção de reutilização de um token já substituído.
    if (storedToken.RevokedAt != null)
    {
        if (storedToken.ReplacedByTokenHash != null)
        {
            await _refreshTokenRepository.RevokeAllActiveByUserIdAsync(
                storedToken.UserId,
                now);

            await _refreshTokenRepository.SaveChangesAsync();

            await RecordSecurityEventAsync(
                storedToken.UserId,
                storedToken.User.Email,
                SecurityEventType.LoginFailed,
                "Refresh token reuse detected. All active sessions were revoked.",
                cancellationToken);
        }

        throw new UnauthorizedAccessException(
            "Refresh Token inválido ou já utilizado.");
    }

    if (storedToken.ExpiresAt <= now)
    {
        throw new UnauthorizedAccessException(
            "Refresh Token inválido ou expirado.");
    }

    if (!storedToken.User.IsActive)
    {
        throw new UnauthorizedAccessException(
            "Esta conta encontra-se desativada.");
    }

    // Criar o novo token sem guardar ainda na base de dados.
    var response = await CreateAuthResponseAsync(
        storedToken.User,
        saveChanges: false);

    storedToken.RevokedAt = now;
    storedToken.ReplacedByTokenHash = HashToken(response.RefreshToken);

    try
    {
        // Guarda a revogação do antigo e a criação do novo na mesma operação.
        await _refreshTokenRepository.SaveChangesAsync();
    }
    catch (Exception e)
    {
        throw new UnauthorizedAccessException(
            "Este Refresh Token já foi utilizado.");
    }

    await RecordSecurityEventAsync(
        storedToken.UserId,
        storedToken.User.Email,
        SecurityEventType.RefreshTokenRotated,
        "Refresh token successfully rotated.",
        cancellationToken);

    return response;
}
        public async Task LogoutAsync(RefreshTokenRequest request, CancellationToken cancellationToken){ 
            var tokenHash = HashToken(request.RefreshToken);

            var storedToken =
                await _refreshTokenRepository.GetByTokenHashAsync(tokenHash);

            if (storedToken == null || storedToken.RevokedAt != null)
                return;

            storedToken.RevokedAt = DateTimeOffset.UtcNow;

            await _refreshTokenRepository.SaveChangesAsync();
          
                await RecordSecurityEventAsync(
            storedToken.User.Id,
            storedToken.User.Email,
            SecurityEventType.Logout,
            "User logged out successfully.",
            cancellationToken);
        }



  private async Task<AuthResponse> CreateAuthResponseAsync(ApplicationUser user,  bool saveChanges = true){ 
        var now = DateTimeOffset.UtcNow;

        var accessTokenExpiresAt =
            now.AddMinutes(_jwtOptions.AccessTokenMinutes);

        var accessToken =  await GenerateAccessTokenAsync(
            user,
            accessTokenExpiresAt);

        var refreshToken = GenerateRefreshToken();

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = HashToken(refreshToken),
            ExpiresAt = now.AddDays(_jwtOptions.RefreshTokenDays)
        };

            await _refreshTokenRepository.AddAsync(refreshTokenEntity);

          if (saveChanges){ 
            await _refreshTokenRepository.SaveChangesAsync();
        }

        return new AuthResponse{ 
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email!,
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = accessTokenExpiresAt
        };
    }

public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
{
    var email = request.email.Trim();

    var user = await _userManager.FindByEmailAsync(email);

    if (user == null || !user.IsActive)
        return;

    await RecordSecurityEventAsync(
        user.Id,
        user.Email,
        SecurityEventType.PasswordResetRequested,
        "Password reset requested.",
        cancellationToken);
        
    // Invalidar códigos anteriores.
    await _passwordResetCodeRepository.InvalidateActiveCodesAsync(
        user.Id,
        cancellationToken);

    var code = GeneratePasswordResetCode();

    var resetCode = new PasswordResetCode
    {
        UserId = user.Id,
        CodeHash = HashPasswordResetCode(code),
        ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(10),
        Attempts = 0
    };

    await _passwordResetCodeRepository.AddAsync(
        resetCode,
        cancellationToken);

    await _passwordResetCodeRepository.SaveChangesAsync(
        cancellationToken);

    var safeName = System.Net.WebUtility.HtmlEncode(user.FullName);
    var safeCode = System.Net.WebUtility.HtmlEncode(code);

    var subject = "Código de recuperação de password - TaskFlow";

    var htmlBody = $"""
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset="UTF-8">
        </head>
        <body style="font-family: Arial, sans-serif; color: #333;">
            <h2>Recuperação de password</h2>

            <p>Olá {safeName},</p>

            <p>
                Recebemos um pedido para redefinir a password
                da tua conta TaskFlow.
            </p>

            <p>O teu código de recuperação é:</p>

            <div style="
                background: #f2f2f2;
                padding: 20px;
                font-size: 30px;
                font-weight: bold;
                letter-spacing: 8px;
                text-align: center;
                border-radius: 8px;">
                {safeCode}
            </div>

            <p>
                Este código expira em 10 minutos
                e só pode ser utilizado uma vez.
            </p>

            <p>
                Se não solicitaste esta recuperação,
                ignora este email.
            </p>

            <p>Equipa TaskFlow</p>
        </body>
        </html>
        """;

    await _emailService.SendEmailAsync(
        user.Email!,
        subject,
        htmlBody,
        cancellationToken);
}

public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
{
    var user = await _userManager.FindByEmailAsync( 
        request.Email.Trim());

    if (user == null || !user.IsActive){ 
        throw new InvalidOperationException( 
            "Código inválido ou expirado.");
    }

    var resetCode =
        await _passwordResetCodeRepository.GetLatestAsync(user.Id, cancellationToken);
  
    if (resetCode == null || resetCode.ExpiresAt <= DateTimeOffset.UtcNow || resetCode.Attempts >= 5)
    {
        throw new InvalidOperationException(
            "Código inválido ou expirado.");
    }

    var providedHash = HashPasswordResetCode(request.Code);

    var storedHash = Convert.FromHexString(resetCode.CodeHash);
    var receivedHash = Convert.FromHexString(providedHash); 

    if (!CryptographicOperations.FixedTimeEquals(
        storedHash,
        receivedHash))
    {
        resetCode.Attempts++;

        await _passwordResetCodeRepository.SaveChangesAsync(
            cancellationToken);

        throw new InvalidOperationException(
            "Código inválido ou expirado.");
    }

    var identityToken =  await _userManager.GeneratePasswordResetTokenAsync(user);

    var result = await _userManager.ResetPasswordAsync(
        user,
        identityToken,
        request.NewPassword);

    if (!result.Succeeded)
    {
        var errors = string.Join(
            "; ",
            result.Errors.Select(x => x.Description));

        throw new InvalidOperationException(errors);
    }

   
    resetCode.UsedAt = DateTimeOffset.UtcNow;


await _refreshTokenRepository.RevokeAllActiveByUserIdAsync(
    user.Id,
    DateTimeOffset.UtcNow);

await _refreshTokenRepository.SaveChangesAsync();

    await _passwordResetCodeRepository.SaveChangesAsync(
        cancellationToken);

  await RecordSecurityEventAsync(
    user.Id,
    user.Email,
    SecurityEventType.PasswordResetCompleted,
    "Password was successfully reset.",
    cancellationToken);
}


public async Task ConfirmEmailAsync(ConfirmEmailRequest request,CancellationToken cancellationToken){ 
    var user = await _userManager.FindByEmailAsync(
        request.Email.Trim());

    if (user is null || user.EmailConfirmed)
        throw new InvalidOperationException(
            "Não foi possível confirmar o email.");

    var confirmationCode =
        await _emailConfirmationRepository.GetLatestAsync(
            user.Id, cancellationToken);

    if (confirmationCode is null ||
        confirmationCode.ExpiresAt <= DateTimeOffset.UtcNow ||
        confirmationCode.Attempts >= 5)
    {
        throw new InvalidOperationException(
            "Código inválido ou expirado.");
    }

    var submittedHash = HashConfirmationCode(request.Code);

    var expectedBytes = Convert.FromHexString(
        confirmationCode.CodeHash);

    var submittedBytes = Convert.FromHexString(submittedHash);

    if (!CryptographicOperations.FixedTimeEquals(
        expectedBytes, submittedBytes))
    {
        confirmationCode.Attempts++;

        await _emailConfirmationRepository.SaveChangesAsync(
            cancellationToken);

        throw new InvalidOperationException(
            "Código inválido ou expirado.");
    }

    var identityToken =
        await _userManager.GenerateEmailConfirmationTokenAsync(user);

    var result = await _userManager.ConfirmEmailAsync(
        user, identityToken);

    if (!result.Succeeded)
    {
        throw new InvalidOperationException(
            "Não foi possível confirmar o email.");
    }

    confirmationCode.UsedAt = DateTimeOffset.UtcNow;

    await _emailConfirmationRepository.SaveChangesAsync(
        cancellationToken);

  await RecordSecurityEventAsync(
    user.Id,
    user.Email,
    SecurityEventType.EmailConfirmed,
    "Email address successfully confirmed.",
    cancellationToken);
}

public async Task ResendConfirmationAsync(ResendConfirmationRequest request, CancellationToken cancellationToken)
{
    var user = await _userManager.FindByEmailAsync(
        request.Email.Trim());

    if (user is null || user.EmailConfirmed || !user.IsActive)
        return;

    await SendConfirmationCodeAsync(user, cancellationToken);

    await RecordSecurityEventAsync(
    user.Id,
    user.Email,
    SecurityEventType.ConfirmationEmailResent,
    "Email confirmation code was resent.",
    cancellationToken);
}
// generate Confirmation code
    private static string GenerateConfirmationCode(){
        return RandomNumberGenerator
            .GetInt32(0, 1_000_000)
            .ToString("D6");//6  numbers 
    }

    private string HashConfirmationCode(string code){ 
        var key = Encoding.UTF8.GetBytes(
            _passwordResetOptions.SecretKey);

        using var hmac = new HMACSHA256(key);

        var hash = hmac.ComputeHash(
            Encoding.UTF8.GetBytes(code));

        return Convert.ToHexString(hash);
    }

private async Task SendConfirmationCodeAsync(ApplicationUser user, CancellationToken cancellationToken){ 
    await _emailConfirmationRepository.InvalidateActiveCodesAsync(
        user.Id, cancellationToken);

    await _emailConfirmationRepository.SaveChangesAsync(
        cancellationToken);

    var code = GenerateConfirmationCode();

        var confirmationCode = new EmailConfirmationCode
        {
            UserId = user.Id,
            CodeHash = HashConfirmationCode(code),
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(10),
            Attempts = 0
        };

    await _emailConfirmationRepository.AddAsync(
        confirmationCode, cancellationToken);

    await _emailConfirmationRepository.SaveChangesAsync(
        cancellationToken);

    var safeName = WebUtility.HtmlEncode(user.FullName);
    var safeCode = WebUtility.HtmlEncode(code);
  
    var htmlBody = $"""
        <h2>Confirmação de Email - TaskFlow</h2>
        <p>Olá, {safeName}!</p>
        <p>Utiliza o código abaixo para confirmar o teu endereço de email:</p>
        <h1>{safeCode}</h1>
        <p>Este código expira em 10 minutos.</p>
        <p>Se não criaste uma conta no TaskFlow, ignora este email.</p>
        """;

    await _emailService.SendEmailAsync(
        user.Email!,
        "Confirmação de Email - TaskFlow",
        htmlBody,
        cancellationToken);
}

  private async Task<string> GenerateAccessTokenAsync(ApplicationUser user,DateTimeOffset expiresAt)
{
    // Get user's global roles from Identity
    var roles = await _userManager.GetRolesAsync(user);

    var claims = new List<Claim>
    {
        new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(JwtRegisteredClaimNames.Email, user.Email!),
        new(ClaimTypes.Name, user.FullName),
        new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
    };

    // Add roles to JWT claims
    claims.AddRange(
        roles.Select(role =>
            new Claim(ClaimTypes.Role, role))
    );

    var key = new SymmetricSecurityKey(
        Encoding.UTF8.GetBytes(_jwtOptions.SecretKey));

    var credentials = new SigningCredentials(
        key,
        SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        issuer: _jwtOptions.Issuer,
        audience: _jwtOptions.Audience,
        claims: claims,
        notBefore: DateTime.UtcNow,
        expires: expiresAt.UtcDateTime,
        signingCredentials: credentials);

    return new JwtSecurityTokenHandler().WriteToken(token);
}
    private static string GenerateRefreshToken(){
        var randomBytes = RandomNumberGenerator.GetBytes(64);

        return Convert.ToBase64String(randomBytes);
    }

    private static string HashToken(string token){
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));

        return Convert.ToHexString(bytes).ToLowerInvariant();
    }


   private async Task NotifyUserAsync(Guid userId,string title,string message,NotificationType type,
            CancellationToken cancellationToken){

        await _notificationService.CreateAsync(
            new CreateNotificationRequest
            {
                UserId = userId,
                Title = title,
                Message = message,
                Type = type,
                SendEmail = true
            },
            cancellationToken);
        }
    private string HashPasswordResetCode(string code){ 
        var key = Encoding.UTF8.GetBytes(
            _passwordResetOptions.SecretKey);

        using var hmac = new HMACSHA256(key);

        var hash = hmac.ComputeHash(
            Encoding.UTF8.GetBytes(code));

        return Convert.ToHexString(hash);
    }


private static string GeneratePasswordResetCode()
{
    return RandomNumberGenerator
        .GetInt32(0, 1_000_000)
        .ToString("D6");
}


private async Task RecordSecurityEventAsync(Guid? userId,string? email,SecurityEventType eventType,
    string description,
    CancellationToken cancellationToken)
{
    try
    {
        await _securityAuditLogService.RecordAsync(
            userId,
            email,
            eventType,
            description,
            cancellationToken);
    }
    catch (Exception ex) when (
        ex is not OperationCanceledException)
    {
        _logger.LogError(
            ex,
            "Failed to record security event {EventType} for {Email}",
            eventType,
            email);
    }
}

}

  


