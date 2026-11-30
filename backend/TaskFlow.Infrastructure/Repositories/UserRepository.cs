using System;
using Microsoft.AspNetCore.Identity;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository{


    private readonly UserManager<ApplicationUser> _userManager;

    public UserRepository(UserManager<ApplicationUser> userManager){ 
        _userManager = userManager;
    }

    public async Task<ApplicationUser?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return await _userManager.FindByEmailAsync(email);
    }
}



