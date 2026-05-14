using LauncherHero.Pro.Shared.Common;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.Mfa;

public sealed record SetupMfaQuery : IRequest<Result<MfaSetupResponse>>;

public sealed record MfaSetupResponse(string QrCodeUrl, string SecretKey);
