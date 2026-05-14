using LauncherHero.Pro.Shared.Common;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.Sessions;

public sealed record TerminateAllSessionsCommand : IRequest<Result>;
