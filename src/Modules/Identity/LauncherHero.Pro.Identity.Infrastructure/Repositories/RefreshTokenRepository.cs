using LauncherHero.Pro.Identity.Domain.Entities;
using LauncherHero.Pro.Identity.Domain.Repositories;
using LauncherHero.Pro.Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LauncherHero.Pro.Identity.Infrastructure.Repositories;

internal sealed class RefreshTokenRepository(IdentityDbContext dbContext) : IRefreshTokenRepository
{
    public async Task<RefreshToken?> GetByTokenAsync(string token, CancellationToken ct = default) =>
        await dbContext.RefreshTokens.FirstOrDefaultAsync(rt => rt.Token == token, ct);

    public async Task AddAsync(RefreshToken refreshToken, CancellationToken ct = default) =>
        await dbContext.RefreshTokens.AddAsync(refreshToken, ct);
}
