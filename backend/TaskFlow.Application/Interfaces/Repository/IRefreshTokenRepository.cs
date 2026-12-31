using System;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Application.Interfaces;

public interface IRefreshTokenRepository
{

      Task<RefreshToken?> GetByTokenHashAsync(string tokenHash);
    Task<List<RefreshToken>> GetActiveByUserIdAsync(Guid userId);

   Task RevokeAllActiveByUserIdAsync(Guid userId, DateTimeOffset now) ; 
      Task AddAsync(RefreshToken refreshToken);

      Task SaveChangesAsync();




      

}
