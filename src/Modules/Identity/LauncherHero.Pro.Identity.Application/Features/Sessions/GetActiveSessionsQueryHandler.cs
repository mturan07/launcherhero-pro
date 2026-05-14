using LauncherHero.Pro.Identity.Domain.Repositories;
using LauncherHero.Pro.Shared.Common;
using LauncherHero.Pro.Shared.Security;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.Sessions;

internal sealed class GetActiveSessionsQueryHandler(
    IUserSessionRepository sessionRepository,
    ICurrentUser currentUser)
    : IRequestHandler<GetActiveSessionsQuery, Result<List<ActiveSessionDto>>>
{
    public async Task<Result<List<ActiveSessionDto>>> Handle(
        GetActiveSessionsQuery request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
            return Error.Unauthorized("Auth.NotAuthenticated", "User is not authenticated.");

        var sessions = await sessionRepository.GetActiveByUserIdAsync(
            currentUser.UserId.Value, cancellationToken);

        var dtos = sessions
            .Select(s => new ActiveSessionDto(
                s.Id,
                s.DeviceName,
                s.IpAddress,
                s.UserAgent,
                s.LastSeenAt,
                s.Id == currentUser.SessionId))
            .ToList();

        return dtos;
    }
}
