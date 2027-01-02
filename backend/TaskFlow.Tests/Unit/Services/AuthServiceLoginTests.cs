
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

using TaskFlow.Application.DTOs.Auth;
using TaskFlow.Application.Interfaces;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Options;
using TaskFlow.Application.Services;
using TaskFlow.Domain.Entites;
using TaskFlow.Domain.Enums;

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
}
