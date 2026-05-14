using LauncherHero.Pro.Identity.Domain.Entities;

namespace LauncherHero.Pro.Identity.Domain.Repositories;

public interface IUserSessionRepository
{
    Task<UserSession?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<UserSession?> GetByRefreshTokenAsync(string refreshToken, CancellationToken ct = default);
    Task<List<UserSession>> GetActiveByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task AddAsync(UserSession session, CancellationToken ct = default);
}
