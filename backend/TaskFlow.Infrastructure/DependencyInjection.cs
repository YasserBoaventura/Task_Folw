using System;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Application.Interfaces;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Services;
using TaskFlow.Domain.Entites;
using TaskFlow.Infrastructure.Data;
using TaskFlow.Infrastructure.Email;
using TaskFlow.Infrastructure.Repositories;

public static class DependencyInjection{


public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {  //auth
        services.AddScoped<IAuthService, AuthService>();
        //project
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<IProjectMemberService, ProjectMemberService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<INotificationService, NotificationService>();
        return services;
    }
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration){  
        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "A connection string DefaultConnection não foi configurada.");

        var serverVersion =
            new MySqlServerVersion(new Version(8, 0, 0));

// email configurations 
services.Configure<SmtpSettings>(
    configuration.GetSection("SmtpSettings"));
   services.AddScoped<IEmailService, SmtpEmailService>();
   
    services.AddScoped<INotificationRepository, NotificationRepository>();

       //projectMember 
        services.AddScoped<IProjectMemberRepository, ProjectMemberRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
         services.AddScoped<ICommentRepository, CommentRepository>();  

       //refreshToken
       services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
       //projects   
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseMySql(connectionString, serverVersion);
        });


        services.AddIdentityCore<ApplicationUser>(options =>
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
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddSignInManager();


        return services;
    }


}
