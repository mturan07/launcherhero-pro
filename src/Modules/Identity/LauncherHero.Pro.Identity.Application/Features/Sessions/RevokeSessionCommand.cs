using LauncherHero.Pro.Shared.Common;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.Sessions;

public sealed record RevokeSessionCommand(Guid SessionId) : IRequest<Result>;
