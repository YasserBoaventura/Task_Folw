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

    public ProjectMemberService(
        IProjectRepository projectRepository,
        IProjectMemberRepository projectMemberRepository,
        IUserRepository userRepository,
        INotificationService notificationService){ 
        _projectRepository = projectRepository;
        _projectMemberRepository = projectMemberRepository;
        _userRepository = userRepository;
        _notificationService = notificationService;
    }

    public async Task<ProjectMemberResponse> AddMemberAsync(Guid projectId,Guid requesterId,AddProjectMemberRequest request,
        CancellationToken cancellationToken){ 
        
        //Procurar o projeto
        var project = await _projectRepository.GetByIdAsync(
            projectId,
            cancellationToken) 
            ?? throw new ProjectNotFoundException();

        //Verificar se o solicitante pertence ao projeto
        var requesterMembership = project.Members
            .FirstOrDefault(m => m.UserId == requesterId);

        if (requesterMembership is null)
        
            throw new ProjectForbiddenException();
 
        //Apenas Owner e Admin podem adicionar membros
        if (requesterMembership.Role != ProjectRole.Owner && requesterMembership.Role != ProjectRole.Admin){
            throw new ProjectForbiddenException();
        }

        // Não permitir alterações em projetos arquivados
        if (project.IsArchived)
            throw new InvalidOperationException(
                "Não é possível adicionar membros a um projeto arquivado.");

        // Validar o papel solicitado
        if (request.Role != ProjectRole.Member && request.Role != ProjectRole.Admin){ 
            throw new ArgumentException(
                "O papel indicado não é válido.");
        }

        // Apenas o Owner pode promover alguém a Admin
        if (request.Role == ProjectRole.Admin &&
            requesterMembership.Role != ProjectRole.Owner){ 
            throw new ProjectForbiddenException();
        }

        // Procurar o utilizador pelo email
        var user = await _userRepository.GetByEmailAsync(
            request.Email.Trim(),
            cancellationToken)
            ?? throw new UserNotFoundException();

        // Verificar se já é membro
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



