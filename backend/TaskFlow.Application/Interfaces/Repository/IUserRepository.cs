using System;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Application.Interfaces.Repository;

public interface IUserRepository{ 
  
    Task<ApplicationUser?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken);

}
