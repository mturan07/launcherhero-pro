using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using LauncherHero.Pro.Identity.Domain.Repositories;
using LauncherHero.Pro.Shared.Caching;
using LauncherHero.Pro.Shared.Common;
using LauncherHero.Pro.Shared.Security;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.Sessions;

internal sealed class RevokeSessionCommandHandler(
    IUserSessionRepository sessionRepository,
    ICacheService cacheService,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RevokeSessionCommand, Result>
{
    public async Task<Result> Handle(
        RevokeSessionCommand request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
            return Result.Failure(Error.Unauthorized("Auth.NotAuthenticated", "User is not authenticated."));

        var session = await sessionRepository.GetByIdAsync(request.SessionId, cancellationToken);

        if (session is null || session.UserId != currentUser.UserId)
            return Result.Failure(Error.NotFound("Session.NotFound", "Session not found."));

        if (!session.IsRevoked)
        {
            session.Revoke();
            await unitOfWork.CommitAsync(cancellationToken);
        }

        // Proactively mark as revoked in Redis so the middleware rejects immediately
        // without waiting for the access token to expire naturally.
        await cacheService.SetAsync(
            $"pro:session:valid:{request.SessionId}",
            false,
            TimeSpan.FromDays(7),
            cancellationToken);

        return Result.Success();
    }
}
