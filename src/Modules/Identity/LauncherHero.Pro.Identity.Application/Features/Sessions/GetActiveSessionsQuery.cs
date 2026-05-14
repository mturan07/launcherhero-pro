using LauncherHero.Pro.Shared.Common;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.Sessions;

public sealed record GetActiveSessionsQuery : IRequest<Result<List<ActiveSessionDto>>>;

public sealed record ActiveSessionDto(
    Guid     Id,
    string   DeviceName,
    string   IpAddress,
    string   UserAgent,
    DateTime LastSeenAt,
    bool     IsCurrent);
