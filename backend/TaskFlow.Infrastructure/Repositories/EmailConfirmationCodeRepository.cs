using System;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces.Repository;
using TaskFlow.Domain.Entites;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Repositories;

public sealed class EmailConfirmationCodeRepository : IEmailConfirmationCodeRepository{


    private readonly ApplicationDbContext _context;

    public EmailConfirmationCodeRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(EmailConfirmationCode code, CancellationToken cancellationToken)
    {
        await _context.EmailConfirmationCodes.AddAsync(
            code, cancellationToken);
    }

    public Task<EmailConfirmationCode?> GetLatestAsync(Guid userId, CancellationToken cancellationToken)
    {
        return _context.EmailConfirmationCodes
            .Where(x => x.UserId == userId && x.UsedAt == null)
            .OrderByDescending(x => x.ExpiresAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task InvalidateActiveCodesAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var codes = await _context.EmailConfirmationCodes
            .Where(x => x.UserId == userId && x.UsedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var code in codes)
        {
            code.UsedAt = DateTimeOffset.UtcNow;
        }
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}


