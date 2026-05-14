using LauncherHero.Pro.Shared.Common;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.Mfa;

public sealed record ConfirmMfaCommand(string Code) : IRequest<Result>;
