using System;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Domain.Entites;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Repositories;


public sealed class PasswordResetCodeRepository: IPasswordResetCodeRepository{ 
    private readonly ApplicationDbContext _context;
  
      public PasswordResetCodeRepository(ApplicationDbContext context){
          _context = context;
      }

    public async Task AddAsync(PasswordResetCode resetCode, CancellationToken cancellationToken)
    {
        await _context.PasswordResetCodes.AddAsync(
            resetCode,
            cancellationToken);
    }

    public Task<PasswordResetCode?> GetLatestAsync(Guid userId, CancellationToken cancellationToken)
    {
        return _context.PasswordResetCodes
            .Where(x =>
                x.UserId == userId &&
                x.UsedAt == null)
            .OrderByDescending(x => x.ExpiresAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task InvalidateActiveCodesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var codes = await _context.PasswordResetCodes
            .Where(x =>
                x.UserId == userId &&
                x.UsedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var code in codes)
        {
            code.UsedAt = DateTimeOffset.UtcNow;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}