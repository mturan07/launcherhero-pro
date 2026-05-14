using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using LauncherHero.Pro.Identity.Domain.Repositories;
using LauncherHero.Pro.Shared.Caching;
using LauncherHero.Pro.Shared.Common;
using LauncherHero.Pro.Shared.Security;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.Sessions;

internal sealed class TerminateAllSessionsCommandHandler(
    IUserSessionRepository sessionRepository,
    ICacheService cacheService,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork)
    : IRequestHandler<TerminateAllSessionsCommand, Result>
{
    public async Task<Result> Handle(
        TerminateAllSessionsCommand request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
            return Result.Failure(Error.Unauthorized("Auth.NotAuthenticated", "User is not authenticated."));

        var sessions = await sessionRepository.GetActiveByUserIdAsync(
            currentUser.UserId.Value, cancellationToken);

        // Revoke all sessions except the one the request is issued from
        var toRevoke = sessions
            .Where(s => s.Id != currentUser.SessionId)
            .ToList();

        foreach (var session in toRevoke)
        {
            session.Revoke();

            await cacheService.SetAsync(
                $"pro:session:valid:{session.Id}",
                false,
                TimeSpan.FromDays(7),
                cancellationToken);
        }

        if (toRevoke.Count > 0)
            await unitOfWork.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
