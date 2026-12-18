using System;
using TaskFlow.Application.DTOs.Notifications;
using TaskFlow.Application.DTOs.Projects.Members;
using TaskFlow.Application.Exceptions;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Entites;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.Services;

public sealed class ProjectMemberService : IProjectMemberService{

    private readonly IProjectRepository _projectRepository;
    private readonly IProjectMemberRepository _projectMemberRepository;
    private readonly IUserRepository _userRepository;
    private readonly INotificationService _notificationService;  

    private readonly  IActivityLogService _activityLogService;

    public ProjectMemberService(
        IProjectRepository projectRepository,
        IProjectMemberRepository projectMemberRepository,
        IUserRepository userRepository,
        INotificationService notificationService, IActivityLogService activityLogService){ 
        _projectRepository = projectRepository;
        _projectMemberRepository = projectMemberRepository;
        _userRepository = userRepository;
        _notificationService = notificationService;
     _activityLogService =activityLogService ; 
    }

    public async Task<ProjectMemberResponse> AddMemberAsync(Guid projectId,Guid requesterId, string actorName, AddProjectMemberRequest request,
        CancellationToken cancellationToken){ 
        

        var project = await _projectRepository.GetByIdAsync(
            projectId,
            cancellationToken) 
            ?? throw new ProjectNotFoundException();


        var requesterMembership = project.Members
            .FirstOrDefault(m => m.UserId == requesterId);

        if (requesterMembership is null)
        
            throw new ProjectForbiddenException();
 
        if (requesterMembership.Role != ProjectRole.Owner && requesterMembership.Role != ProjectRole.Admin){
            throw new ProjectForbiddenException();
        }
 
        if (project.IsArchived)
            throw new InvalidOperationException(
                "Não é possível adicionar membros a um projeto arquivado.");

 
        if (request.Role != ProjectRole.Member && request.Role != ProjectRole.Admin){ 
            throw new ArgumentException(
                "O papel indicado não é válido.");
        }

   
        if (request.Role == ProjectRole.Admin &&
            requesterMembership.Role != ProjectRole.Owner){ 
            throw new ProjectForbiddenException();
        }

       
        var user = await _userRepository.GetByEmailAsync(
            request.Email.Trim(),
            cancellationToken)
            ?? throw new UserNotFoundException();

        
        var alreadyMember = await _projectMemberRepository.ExistsAsync(
            projectId,
            user.Id,
            cancellationToken);

        if (alreadyMember)
            throw new ProjectMemberAlreadyExistsException();

        // Criar a associação
        var membership = new ProjectMember{
            ProjectId = projectId,
            UserId = user.Id,
            Role = request.Role,
            JoinedAt = DateTimeOffset.UtcNow
        };

        await _projectMemberRepository.AddAsync(membership,cancellationToken);

        await _projectMemberRepository.SaveChangesAsync(
            cancellationToken);

 await _activityLogService.RecordAsync(
        projectId: project.Id,
        actorUserId: requesterId,
        actorName: actorName,
        action: ActivityAction.MemberAdded,
        targetType: ActivityTargetType.ProjectMember,
        targetId: user.Id,
        description: $"Added {user.FullName} to project '{project.Name}' as {membership.Role}",
        changes: new
        {
            MemberUserId = user.Id,
            MemberName = user.FullName,
            Role = membership.Role
        },
        cancellationToken: cancellationToken
    );
      //send notification to the new member 
            await  NotifyUserAsync(
                    membership.UserId, 
                   "Adicionado a um projeto",
                    $"Foste adicionado ao projeto {project.Name}.",
                    NotificationType.ProjectMemberAdded,
                cancellationToken);
                
                
        return new ProjectMemberResponse{ 
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Role = membership.Role,
            JoinedAt = membership.JoinedAt
        };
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
}



