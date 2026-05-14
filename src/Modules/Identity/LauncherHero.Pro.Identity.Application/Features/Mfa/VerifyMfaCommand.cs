using LauncherHero.Pro.Identity.Application.Features.Login;
using LauncherHero.Pro.Shared.Common;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.Mfa;

public sealed record VerifyMfaCommand(
    string  MfaToken,
    string  Code,
    string  IpAddress,
    string? DeviceId,
    string  DeviceName,
    string  UserAgent) : IRequest<Result<LoginUserResponse>>;
