using LauncherHero.Pro.Identity.Domain.Entities;
using LauncherHero.Pro.Identity.Domain.Repositories;
using LauncherHero.Pro.Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LauncherHero.Pro.Identity.Infrastructure.Repositories;

internal sealed class UserSessionRepository(IdentityDbContext dbContext) : IUserSessionRepository
{
    public Task<UserSession?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.UserSessions.FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<UserSession?> GetByRefreshTokenAsync(string refreshToken, CancellationToken ct = default) =>
        dbContext.UserSessions.FirstOrDefaultAsync(s => s.RefreshToken == refreshToken, ct);

    public Task<List<UserSession>> GetActiveByUserIdAsync(Guid userId, CancellationToken ct = default) =>
        dbContext.UserSessions
            .Where(s => s.UserId == userId && !s.IsRevoked)
            .OrderByDescending(s => s.LastSeenAt)
            .ToListAsync(ct);

    public async Task AddAsync(UserSession session, CancellationToken ct = default) =>
        await dbContext.UserSessions.AddAsync(session, ct);
}
