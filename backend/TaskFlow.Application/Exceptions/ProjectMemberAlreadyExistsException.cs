using System;

namespace TaskFlow.Application.Exceptions;

public sealed class ProjectMemberAlreadyExistsException :Exception{
  
  public ProjectMemberAlreadyExistsException()
        : base("Este utilizador já é membro do projeto.") {
  }

}  
