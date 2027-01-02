
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

using TaskFlow.Application.DTOs.Auth;
using TaskFlow.Application.Interfaces;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Options;
using TaskFlow.Application.Services;
using TaskFlow.Domain.Entites;
using TaskFlow.Domain.Enums;
using TaskFlow.Application.DTOs.Notifications;
using System.Security.Cryptography;
using System.Text;

namespace TaskFlow.Tests.Unit.Services;

public sealed class AuthServiceLoginTests{  
    private readonly Mock<UserManager<ApplicationUser>> _userManager;
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepository;
    private readonly Mock<INotificationService> _notificationService;
    private readonly Mock<IPasswordResetCodeRepository> _passwordResetRepository;
    private readonly Mock<IEmailConfirmationCodeRepository> _emailConfirmationRepository;
    private readonly Mock<IActivityLogService> _activityLogService;
    private readonly Mock<ISecurityAuditLogService> _securityAuditLogService;
    private readonly Mock<IEmailService> _emailService;
    private readonly Mock<ILogger<AuthService>> _logger;

    private readonly AuthService _authService;

        private const string PasswordSecret =
        "TaskFlow-Test-Password-Reset-Secret-Key";

    public AuthServiceLoginTests()
    {

        
        var userStore = new Mock<IUserStore<ApplicationUser>>();

        _userManager = new Mock<UserManager<ApplicationUser>>(
            userStore.Object,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!);

        _refreshTokenRepository = new Mock<IRefreshTokenRepository>();
        _notificationService = new Mock<INotificationService>();
        _passwordResetRepository = new Mock<IPasswordResetCodeRepository>();
        _emailConfirmationRepository = new Mock<IEmailConfirmationCodeRepository>();
        _activityLogService = new Mock<IActivityLogService>();
        _securityAuditLogService = new Mock<ISecurityAuditLogService>();
        _emailService = new Mock<IEmailService>();
        _logger = new Mock<ILogger<AuthService>>();

        _securityAuditLogService
            .Setup(x => x.RecordAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string?>(),
                It.IsAny<SecurityEventType>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var jwtOptions = Options.Create(new JwtOptions
        {
            SecretKey = "TaskFlow-Test-Secret-Key-At-Least-32-Characters",
            Issuer = "TaskFlow.Tests",
            Audience = "TaskFlow.Tests",
            AccessTokenMinutes = 15,
            RefreshTokenDays = 7
        });

        var passwordResetOptions = Options.Create(new PasswordResetOptions
        {
            SecretKey = "TaskFlow-Test-Password-Reset-Secret-Key"
        });

        _authService = new AuthService(
            _userManager.Object,
            _refreshTokenRepository.Object,
            _notificationService.Object,
            _passwordResetRepository.Object,
            _emailConfirmationRepository.Object,
            _activityLogService.Object,
            _securityAuditLogService.Object,
            passwordResetOptions,
            jwtOptions,
            _logger.Object,
            _emailService.Object);
    }

    private static ApplicationUser CreateUser(bool isActive = true, bool emailConfirmed = true)
    {
        return new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "user@taskflow.com",
            UserName = "user@taskflow.com",
            FullName = "TaskFlow Test User",
            IsActive = isActive,
            EmailConfirmed = emailConfirmed
        };
    }

      private static RefreshToken CreateRefreshToken(
        ApplicationUser user,
        DateTimeOffset? expiresAt = null,
        DateTimeOffset? revokedAt = null,
        string? replacedByTokenHash = null)
    {
        return new RefreshToken
        {
            UserId = user.Id,
            User = user,
            TokenHash = "stored-token-hash",
            ExpiresAt = expiresAt ?? DateTimeOffset.UtcNow.AddDays(7),
            RevokedAt = revokedAt,
            ReplacedByTokenHash = replacedByTokenHash
        };
    }

        private static string HashCode(string code)
    {
        using var hmac = new HMACSHA256(
            Encoding.UTF8.GetBytes(PasswordSecret));

        return Convert.ToHexString(
            hmac.ComputeHash(Encoding.UTF8.GetBytes(code)));
    }

    private static LoginRequest CreateLoginRequest()
    {
        return new LoginRequest
        {
            Email = "user@taskflow.com",
            Password = "CorrectPassword123!"
        };
    }

    [Fact]
    public async Task LoginAsync_ShouldThrow_WhenUserDoesNotExist(){ 
        var request = CreateLoginRequest();

        _userManager
            .Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync((ApplicationUser?)null);

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.LoginAsync(request, CancellationToken.None));

        Assert.Equal("Email ou password inválidos.", exception.Message);

        _userManager.Verify(
            x => x.CheckPasswordAsync(
                It.IsAny<ApplicationUser>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ShouldThrow_WhenAccountIsLockedOut(){ 
        var user = CreateUser();
        var request = CreateLoginRequest();

        _userManager
            .Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync(user);

        _userManager
            .Setup(x => x.IsLockedOutAsync(user))
            .ReturnsAsync(true);

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.LoginAsync(request, CancellationToken.None));

        Assert.Contains("bloqueada", exception.Message);

        _userManager.Verify(
            x => x.CheckPasswordAsync(
                It.IsAny<ApplicationUser>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ShouldThrow_WhenAccountIsInactive(){ 
        var user = CreateUser(isActive: false);
        var request = CreateLoginRequest();

        _userManager
            .Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync(user);

        _userManager
            .Setup(x => x.IsLockedOutAsync(user))
            .ReturnsAsync(false);

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.LoginAsync(request, CancellationToken.None));

        Assert.Contains("desativada", exception.Message);

        _userManager.Verify(
            x => x.CheckPasswordAsync(
                It.IsAny<ApplicationUser>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ShouldThrow_WhenEmailIsNotConfirmed(){ 
        var user = CreateUser(emailConfirmed: false);
        var request = CreateLoginRequest();

        _userManager
            .Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync(user);

        _userManager
            .Setup(x => x.IsLockedOutAsync(user))
            .ReturnsAsync(false);

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.LoginAsync(request, CancellationToken.None));

        Assert.Contains("confirmar o teu email", exception.Message);

        _userManager.Verify(
            x => x.CheckPasswordAsync(
                It.IsAny<ApplicationUser>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ShouldRegisterFailedAttempt_WhenPasswordIsIncorrect(){ 
        var user = CreateUser();
        var request = CreateLoginRequest();

        _userManager
            .Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync(user);

        _userManager
            .Setup(x => x.IsLockedOutAsync(user))
            .ReturnsAsync(false);

        _userManager
            .Setup(x => x.CheckPasswordAsync(user, request.Password))
            .ReturnsAsync(false);

        _userManager
            .Setup(x => x.AccessFailedAsync(user))
            .ReturnsAsync(IdentityResult.Success);

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.LoginAsync(request, CancellationToken.None));

        Assert.Equal("Email ou password inválidos.", exception.Message);

        _userManager.Verify(
            x => x.AccessFailedAsync(user),
            Times.Once);

        _userManager.Verify(
            x => x.ResetAccessFailedCountAsync(user),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ShouldResetFailedAttempts_WhenLoginIsSuccessful(){ 
        var user = CreateUser();
        var request = CreateLoginRequest();

        _userManager
            .Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync(user);

        _userManager
            .Setup(x => x.IsLockedOutAsync(user))
            .ReturnsAsync(false);

        _userManager
            .Setup(x => x.CheckPasswordAsync(user, request.Password))
            .ReturnsAsync(true);

        _userManager
            .Setup(x => x.ResetAccessFailedCountAsync(user))
            .ReturnsAsync(IdentityResult.Success);

        _userManager
            .Setup(x => x.GetRolesAsync(user))
            .ReturnsAsync((IList<string>)new List<string>
            {
                "User"
            });

        _refreshTokenRepository
            .Setup(x => x.AddAsync(It.IsAny<RefreshToken>()))
            .Returns(Task.CompletedTask);

        _refreshTokenRepository
            .Setup(x => x.SaveChangesAsync())
            .Returns(Task.CompletedTask);

        var response = await _authService.LoginAsync(
            request,
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(user.Id, response.UserId);
        Assert.Equal(user.Email, response.Email);
        Assert.Equal(user.FullName, response.FullName);
        Assert.NotEmpty(response.AccessToken);
        Assert.NotEmpty(response.RefreshToken);

        _userManager.Verify(
            x => x.ResetAccessFailedCountAsync(user),
            Times.Once);

        _refreshTokenRepository.Verify(
            x => x.AddAsync(It.IsAny<RefreshToken>()),
            Times.Once);

        _refreshTokenRepository.Verify(
            x => x.SaveChangesAsync(),
            Times.Once);
    }

    [Fact]
    public async Task LoginAsync_ShouldTrimEmail_WhenFindingUser()
    {
        var user = CreateUser();

        var request = new LoginRequest
        {
            Email = "  user@taskflow.com  ",
            Password = "CorrectPassword123!"
        };

        _userManager
            .Setup(x => x.FindByEmailAsync("user@taskflow.com"))
            .ReturnsAsync(user);

        _userManager
            .Setup(x => x.IsLockedOutAsync(user))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.LoginAsync(request, CancellationToken.None));

        _userManager.Verify(
            x => x.FindByEmailAsync("user@taskflow.com"),
            Times.Once);
    }


  [Fact]
    public async Task RegisterAsync_ShouldThrow_WhenIdentityCreationFails()
    {
        _userManager
            .Setup(x => x.FindByEmailAsync("new@taskflow.com"))
            .ReturnsAsync((ApplicationUser?)null);

        _userManager
            .Setup(x => x.CreateAsync(
                It.IsAny<ApplicationUser>(),
                It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(
                new IdentityError { Description = "Invalid password." }));

        var request = new RegisterRequest
        {
            Email = "new@taskflow.com",
            FullName = "New User",
            Password = "weak"
        };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.RegisterAsync(
                request,
                CancellationToken.None));

        Assert.Contains("Invalid password", exception.Message);
    } 
        [Fact]
        public async Task FindAllAsync_ShouldReturnAllUsers(){
            var users = new List<ApplicationUser>
            {
                CreateUser(),
                CreateUser(),
                CreateUser()
            };

            _userManager
                .SetupGet(x => x.Users)
                .Returns(users.AsQueryable());

            var result = await _authService.FindAllAsync();

            Assert.Equal(3, result.Count);
            Assert.Contains(result, x => x.Id == users[0].Id);
            Assert.Contains(result, x => x.Id == users[1].Id);
        }

    [Fact] 
    public async Task RefreshAsync_ShouldThrow_WhenTokenDoesNotExist()
    {
        _refreshTokenRepository
            .Setup(x => x.GetByTokenHashAsync(It.IsAny<string>()))
            .ReturnsAsync((RefreshToken?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.RefreshAsync(
                new RefreshTokenRequest { RefreshToken = "invalid-token" },
                CancellationToken.None));
    }  

[Fact]
 public async Task RefreshAsync_ShouldThrow_WhenTokenIsExpired()
    {
        var user = CreateUser();

  var storedToken = CreateRefreshToken(
            user,
            expiresAt: DateTimeOffset.UtcNow.AddMinutes(-1));

        _refreshTokenRepository
            .Setup(x => x.GetByTokenHashAsync(It.IsAny<string>()))
            .ReturnsAsync(storedToken);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.RefreshAsync(
                new RefreshTokenRequest { RefreshToken = "expired-token" },
                CancellationToken.None));
    }

  [Fact]
    public async Task RefreshAsync_ShouldRevokeAllSessions_WhenTokenReuseIsDetected(){ 
        var user = CreateUser();

        var storedToken = CreateRefreshToken(
            user,
            revokedAt: DateTimeOffset.UtcNow.AddMinutes(-1),
            replacedByTokenHash: "replacement-hash");

        _refreshTokenRepository
            .Setup(x => x.GetByTokenHashAsync(It.IsAny<string>()))
            .ReturnsAsync(storedToken);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.RefreshAsync(
                new RefreshTokenRequest { RefreshToken = "reused-token" },
                CancellationToken.None));

        _refreshTokenRepository.Verify(x =>
            x.RevokeAllActiveByUserIdAsync(
                user.Id,
                It.IsAny<DateTimeOffset>()), Times.Once);

        _refreshTokenRepository.Verify(
            x => x.SaveChangesAsync(), Times.Once);
    }


 [Fact]
    public async Task RefreshAsync_ShouldThrow_WhenUserIsInactive()
    {
        var user = CreateUser(isActive: false);
        var storedToken = CreateRefreshToken(user);

        _refreshTokenRepository
            .Setup(x => x.GetByTokenHashAsync(It.IsAny<string>()))
            .ReturnsAsync(storedToken);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.RefreshAsync(
                new RefreshTokenRequest { RefreshToken = "valid-token" },
                CancellationToken.None));
    }

    [Fact]
    public async Task RefreshAsync_ShouldRotateToken_WhenTokenIsValid()
    {
        var user = CreateUser();
        var storedToken = CreateRefreshToken(user);

        _refreshTokenRepository
            .Setup(x => x.GetByTokenHashAsync(It.IsAny<string>()))
            .ReturnsAsync(storedToken);

        _userManager
            .Setup(x => x.GetRolesAsync(user))
            .ReturnsAsync(new List<string>());

        RefreshToken? newStoredToken = null;

        _refreshTokenRepository
            .Setup(x => x.AddAsync(It.IsAny<RefreshToken>()))
            .Callback<RefreshToken>(token => newStoredToken = token)
            .Returns(Task.CompletedTask);

        var result = await _authService.RefreshAsync(
            new RefreshTokenRequest { RefreshToken = "valid-token" },
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));

        Assert.NotNull(newStoredToken);
        Assert.Equal(user.Id, newStoredToken.UserId);

        Assert.NotNull(storedToken.RevokedAt);
        Assert.NotNull(storedToken.ReplacedByTokenHash);
        Assert.Equal(2, storedToken.Version);

        _refreshTokenRepository.Verify(
            x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task LogoutAsync_ShouldRevokeActiveToken()
    {
        var user = CreateUser();
        var storedToken = CreateRefreshToken(user);

        _refreshTokenRepository
            .Setup(x => x.GetByTokenHashAsync(It.IsAny<string>()))
            .ReturnsAsync(storedToken);

        await _authService.LogoutAsync(
            new RefreshTokenRequest { RefreshToken = "valid-token" },
            CancellationToken.None);

        Assert.NotNull(storedToken.RevokedAt);

        _refreshTokenRepository.Verify(
            x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task LogoutAsync_ShouldDoNothing_WhenTokenDoesNotExist()
    {
        _refreshTokenRepository
            .Setup(x => x.GetByTokenHashAsync(It.IsAny<string>()))
            .ReturnsAsync((RefreshToken?)null);

        await _authService.LogoutAsync(
            new RefreshTokenRequest { RefreshToken = "unknown-token" },
            CancellationToken.None);

        _refreshTokenRepository.Verify(
            x => x.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task LogoutAsync_ShouldDoNothing_WhenTokenIsAlreadyRevoked()
    {
        var user = CreateUser();

        var storedToken = CreateRefreshToken(
            user,
            revokedAt: DateTimeOffset.UtcNow.AddMinutes(-1));

        _refreshTokenRepository
            .Setup(x => x.GetByTokenHashAsync(It.IsAny<string>()))
            .ReturnsAsync(storedToken);

        await _authService.LogoutAsync(
            new RefreshTokenRequest { RefreshToken = "revoked-token" },
            CancellationToken.None);

        _refreshTokenRepository.Verify(
            x => x.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task ForgotPasswordAsync_ShouldDoNothing_WhenUserDoesNotExist()
    {
        _userManager
            .Setup(x => x.FindByEmailAsync("unknown@taskflow.com"))
            .ReturnsAsync((ApplicationUser?)null);

        await _authService.ForgotPasswordAsync(
            new ForgotPasswordRequest { email = "unknown@taskflow.com" },
            CancellationToken.None);

        _passwordResetRepository.Verify(
            x => x.AddAsync(
                It.IsAny<PasswordResetCode>(),
                It.IsAny<CancellationToken>()), Times.Never);

        _emailService.Verify(x => x.SendEmailAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ForgotPasswordAsync_ShouldDoNothing_WhenUserIsInactive()
    {
        var user = CreateUser(isActive: false);

        _userManager
            .Setup(x => x.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);

        await _authService.ForgotPasswordAsync(
            new ForgotPasswordRequest { email = user.Email! },
            CancellationToken.None);

        _passwordResetRepository.Verify(
            x => x.AddAsync(
                It.IsAny<PasswordResetCode>(),
                It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ForgotPasswordAsync_ShouldCreateCodeAndSendEmail()
    {
        var user = CreateUser();

        _userManager
            .Setup(x => x.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);

        PasswordResetCode? savedCode = null;

        _passwordResetRepository
            .Setup(x => x.AddAsync(
                It.IsAny<PasswordResetCode>(),
                It.IsAny<CancellationToken>()))
            .Callback<PasswordResetCode, CancellationToken>(
                (code, _) => savedCode = code)
            .Returns(Task.CompletedTask);

        await _authService.ForgotPasswordAsync(
            new ForgotPasswordRequest { email = user.Email! },
            CancellationToken.None);

        Assert.NotNull(savedCode);
        Assert.Equal(user.Id, savedCode.UserId);
        Assert.Equal(0, savedCode.Attempts);
        Assert.Equal(64, savedCode.CodeHash.Length);
        Assert.True(savedCode.ExpiresAt > DateTimeOffset.UtcNow);

        _passwordResetRepository.Verify(x =>
            x.InvalidateActiveCodesAsync(
                user.Id,
                It.IsAny<CancellationToken>()), Times.Once);

        _emailService.Verify(x => x.SendEmailAsync(
            user.Email!,
            It.IsAny<string>(),
            It.Is<string>(body => body.Contains("TaskFlow")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResetPasswordAsync_ShouldThrow_WhenUserDoesNotExist()
    {
        _userManager
            .Setup(x => x.FindByEmailAsync("unknown@taskflow.com"))
            .ReturnsAsync((ApplicationUser?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.ResetPasswordAsync(
                new ResetPasswordRequest
                {
                    Email = "unknown@taskflow.com",
                    Code = "123456",
                    NewPassword = "NewStrongPassword123!"
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task ResetPasswordAsync_ShouldThrow_WhenCodeIsExpired()
    {
        var user = CreateUser();

        _userManager
            .Setup(x => x.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);

        _passwordResetRepository
            .Setup(x => x.GetLatestAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PasswordResetCode
            {
                UserId = user.Id,
                CodeHash = HashCode("123456"),
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1),
                Attempts = 0
            });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.ResetPasswordAsync(
                new ResetPasswordRequest
                {
                    Email = user.Email!,
                    Code = "123456",
                    NewPassword = "NewStrongPassword123!"
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task ResetPasswordAsync_ShouldIncreaseAttempts_WhenCodeIsIncorrect()
    {
        var user = CreateUser();

        var resetCode = new PasswordResetCode
        {
            UserId = user.Id,
            CodeHash = HashCode("123456"),
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5),
            Attempts = 0
        };

        _userManager
            .Setup(x => x.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);

        _passwordResetRepository
            .Setup(x => x.GetLatestAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(resetCode);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.ResetPasswordAsync(
                new ResetPasswordRequest
                {
                    Email = user.Email!,
                    Code = "999999",
                    NewPassword = "NewStrongPassword123!"
                },
                CancellationToken.None));

        Assert.Equal(1, resetCode.Attempts);

        _passwordResetRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ResetPasswordAsync_ShouldResetPasswordAndRevokeSessions()
    {
        var user = CreateUser();

        var resetCode = new PasswordResetCode
        {
            UserId = user.Id,
            CodeHash = HashCode("123456"),
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5),
            Attempts = 0
        };

        _userManager
            .Setup(x => x.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);

        _passwordResetRepository
            .Setup(x => x.GetLatestAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(resetCode);

        _userManager
            .Setup(x => x.GeneratePasswordResetTokenAsync(user))
            .ReturnsAsync("identity-reset-token");

        _userManager
            .Setup(x => x.ResetPasswordAsync(
                user,
                "identity-reset-token",
                "NewStrongPassword123!"))
            .ReturnsAsync(IdentityResult.Success);

        await _authService.ResetPasswordAsync(
            new ResetPasswordRequest
            {
                Email = user.Email!,
                Code = "123456",
                NewPassword = "NewStrongPassword123!"
            },
            CancellationToken.None);

        Assert.NotNull(resetCode.UsedAt);

        _refreshTokenRepository.Verify(x =>
            x.RevokeAllActiveByUserIdAsync(
                user.Id,
                It.IsAny<DateTimeOffset>()), Times.Once);

        _refreshTokenRepository.Verify(
            x => x.SaveChangesAsync(), Times.Once);

        _userManager.Verify(x => x.ResetPasswordAsync(
            user,
            "identity-reset-token",
            "NewStrongPassword123!"), Times.Once);
    }


    [Fact]
    public async Task ConfirmEmailAsync_ShouldThrow_WhenUserDoesNotExist()
    {
        _userManager
            .Setup(x => x.FindByEmailAsync("unknown@taskflow.com"))
            .ReturnsAsync((ApplicationUser?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.ConfirmEmailAsync(
                new ConfirmEmailRequest
                {
                    Email = "unknown@taskflow.com",
                    Code = "123456"
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task ConfirmEmailAsync_ShouldThrow_WhenCodeIsExpired()
    {
        var user = CreateUser(emailConfirmed: false);

        _userManager
            .Setup(x => x.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);

        _emailConfirmationRepository
            .Setup(x => x.GetLatestAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EmailConfirmationCode
            {
                UserId = user.Id,
                CodeHash = HashCode("123456"),
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1),
                Attempts = 0
            });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.ConfirmEmailAsync(
                new ConfirmEmailRequest
                {
                    Email = user.Email!,
                    Code = "123456"
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task ConfirmEmailAsync_ShouldIncreaseAttempts_WhenCodeIsIncorrect()
    {
        var user = CreateUser(emailConfirmed: false);

        var confirmationCode = new EmailConfirmationCode
        {
            UserId = user.Id,
            CodeHash = HashCode("123456"),
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5),
            Attempts = 0
        };

        _userManager
            .Setup(x => x.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);

        _emailConfirmationRepository
            .Setup(x => x.GetLatestAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(confirmationCode);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.ConfirmEmailAsync(
                new ConfirmEmailRequest
                {
                    Email = user.Email!,
                    Code = "999999"
                },
                CancellationToken.None));

        Assert.Equal(1, confirmationCode.Attempts);

        _emailConfirmationRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConfirmEmailAsync_ShouldConfirmUser_WhenCodeIsCorrect()
    {
        var user = CreateUser(emailConfirmed: false);

        var confirmationCode = new EmailConfirmationCode
        {
            UserId = user.Id,
            CodeHash = HashCode("123456"),
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5),
            Attempts = 0
        };

        _userManager
            .Setup(x => x.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);

        _emailConfirmationRepository
            .Setup(x => x.GetLatestAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(confirmationCode);

        _userManager
            .Setup(x => x.GenerateEmailConfirmationTokenAsync(user))
            .ReturnsAsync("identity-confirmation-token");

        _userManager
            .Setup(x => x.ConfirmEmailAsync(
                user,
                "identity-confirmation-token"))
            .ReturnsAsync(IdentityResult.Success);

        await _authService.ConfirmEmailAsync(
            new ConfirmEmailRequest
            {
                Email = user.Email!,
                Code = "123456"
            },
            CancellationToken.None);

        Assert.NotNull(confirmationCode.UsedAt);

        _userManager.Verify(x => x.ConfirmEmailAsync(
            user,
            "identity-confirmation-token"), Times.Once);
    }

    [Fact]
    public async Task ResendConfirmationAsync_ShouldSendNewCode_WhenUserIsUnconfirmed()
    {
        var user = CreateUser(emailConfirmed: false);

        _userManager
            .Setup(x => x.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);

        await _authService.ResendConfirmationAsync(
            new ResendConfirmationRequest { Email = user.Email! },
            CancellationToken.None);

        _emailConfirmationRepository.Verify(x =>
            x.InvalidateActiveCodesAsync(
                user.Id,
                It.IsAny<CancellationToken>()), Times.Once);

        _emailService.Verify(x => x.SendEmailAsync(
            user.Email!,
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResendConfirmationAsync_ShouldDoNothing_WhenEmailIsAlreadyConfirmed()
    {
        var user = CreateUser(emailConfirmed: true);

        _userManager
            .Setup(x => x.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);

        await _authService.ResendConfirmationAsync(
            new ResendConfirmationRequest { Email = user.Email! },
            CancellationToken.None);

        _emailService.Verify(x => x.SendEmailAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResendConfirmationAsync_ShouldDoNothing_WhenUserIsInactive()
    {
        var user = CreateUser(
            isActive: false,
            emailConfirmed: false);

        _userManager
            .Setup(x => x.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);

        await _authService.ResendConfirmationAsync(
            new ResendConfirmationRequest { Email = user.Email! },
            CancellationToken.None);

        _emailService.Verify(x => x.SendEmailAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }


    [Fact]
    public async Task FindAllAsync_ShouldReturnEmptyList_WhenThereAreNoUsers()
    {
        _userManager
            .SetupGet(x => x.Users)
            .Returns(new List<ApplicationUser>().AsQueryable());

        var result = await _authService.FindAllAsync();

        Assert.Empty(result);
    }
     [Fact]
    public async Task RegisterAsync_ShouldThrow_WhenEmailAlreadyExists(){
         var existingUser = CreateUser();

        _userManager
            .Setup(x => x.FindByEmailAsync(existingUser.Email!))
            .ReturnsAsync(existingUser);

        var request = new RegisterRequest
        {
            Email = existingUser.Email!,
            FullName = "Another User",
            Password = "StrongPassword123!"
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.RegisterAsync(
                request,
                CancellationToken.None));

        _userManager.Verify(x => x.CreateAsync(
            It.IsAny<ApplicationUser>(),
            It.IsAny<string>()), Times.Never);
    }

 [Fact]
    public async Task RegisterAsync_ShouldCreateUserAndSendConfirmation(){ 
        var cancellationToken = CancellationToken.None;
        ApplicationUser? createdUser = null;

        _userManager
            .Setup(x => x.FindByEmailAsync("new@taskflow.com"))
            .ReturnsAsync((ApplicationUser?)null);

        _userManager
            .Setup(x => x.CreateAsync(
                It.IsAny<ApplicationUser>(),
                "StrongPassword123!"))
            .Callback<ApplicationUser, string>((user, _) => createdUser = user)
            .ReturnsAsync(IdentityResult.Success);

        var request = new RegisterRequest
        {
            Email = " new@taskflow.com ",
            FullName = " New User ",
            Password = "StrongPassword123!"
        };

        var result = await _authService.RegisterAsync(
            request,
            cancellationToken);

        Assert.NotNull(createdUser);
        Assert.Equal("new@taskflow.com", createdUser.Email);
        Assert.Equal("New User", createdUser.FullName);
        Assert.True(createdUser.IsActive);
        Assert.False(createdUser.EmailConfirmed);

        Assert.Equal("new@taskflow.com", result.Email);

        _emailService.Verify(x => x.SendEmailAsync(
            "new@taskflow.com",
            It.IsAny<string>(),
            It.IsAny<string>(),
            cancellationToken), Times.Once);

        _notificationService.Verify(x => x.CreateAsync(
            It.IsAny<CreateNotificationRequest>(),
            cancellationToken), Times.Once);
    }



}
