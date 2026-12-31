
using System;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Application.Interfaces;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Options;
using TaskFlow.Application.Services;
using TaskFlow.Domain.Entites;
using TaskFlow.Infrastructure.Data;
using TaskFlow.Infrastructure.Email;
using TaskFlow.Infrastructure.Repositories;
using TaskFlow.Infrastructure.Storage;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Authentication
        services.AddScoped<IAuthService, AuthService>();

        // Comments
        services.AddScoped<ICommentService, CommentService>();

        // Projects
        services.AddScoped<IProjectService, ProjectService>();

        // Project Members
        services.AddScoped<IProjectMemberService, ProjectMemberService>();

        // Tasks
        services.AddScoped<ITaskService, TaskService>();

        // Notifications
        services.AddScoped<INotificationService, NotificationService>();

        // Calendar
        services.AddScoped<ICalendarService, CalendarService>();
        
        //Logs
        services.AddScoped<IActivityLogService, ActivityLogService>();

        services.AddScoped<ISecurityAuditLogService,SecurityAuditLogService>();

   // Attachments
      services.AddScoped<IAttachmentService, AttachmentService>();

// reports 
      services.AddScoped<IReportService, ReportService>();
//analytics 
services.AddScoped<IAnalyticsService, AnalyticsService>();
        return services;
    }

    public static IServiceCollection AddInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "A connection string DefaultConnection não foi configurada.");

        var serverVersion =
            new MySqlServerVersion(new Version(8, 0, 0));

        // Database
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseMySql(connectionString, serverVersion);
        });

        // Identity
        // Identity
services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(10);
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

        // Email configuration
        services.Configure<SmtpSettings>(
            configuration.GetSection("SmtpSettings"));
 
     //email
        services.AddScoped<IEmailService, SmtpEmailService>();

    
    //PasswordReset 
        services.AddScoped<IPasswordResetCodeRepository, PasswordResetCodeRepository>();

        // Notification
        services.AddScoped<INotificationRepository, NotificationRepository>();

        // Project Members
        services.AddScoped<IProjectMemberRepository, ProjectMemberRepository>();

        services.AddScoped<IUserRepository, UserRepository>();

        // Comments
        services.AddScoped<ICommentRepository, CommentRepository>();

        // Refresh Tokens
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

        // Projects
        services.AddScoped<IProjectRepository, ProjectRepository>();

        // Tasks
        services.AddScoped<ITaskRepository, TaskRepository>();

        // Calendar
        services.AddScoped<ICalendarRepository, CalendarRepository>();
       // EmailConfirmation
       
       services.AddScoped<IEmailConfirmationCodeRepository,EmailConfirmationCodeRepository>();

          //ActivityLog 
           services.AddScoped<IActivityLogRepository, ActivityLogRepository>();
     //SecurityAudity
     services.AddScoped<ISecurityAuditLogRepository, SecurityAuditLogRepository>();

     // Attachments
    services.AddScoped<IAttachmentRepository, AttachmentRepository>();
    //FileStor
    services.AddScoped<IFileStorageService, LocalFileStorageService>();

//reports
  services.AddScoped<IReportRepository, ReportRepository>();

  //analytics 
  services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
    services.Configure<AttachmentStorageOptions>(
    configuration.GetSection("AttachmentStorage"));

        return services;
    }
}
