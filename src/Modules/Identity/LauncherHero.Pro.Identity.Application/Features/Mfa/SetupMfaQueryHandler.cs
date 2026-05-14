using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using LauncherHero.Pro.Identity.Domain.Repositories;
using LauncherHero.Pro.Shared.Caching;
using LauncherHero.Pro.Shared.Common;
using LauncherHero.Pro.Shared.Security;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.Mfa;

internal sealed class SetupMfaQueryHandler(
    IUserRepository userRepository,
    ITotpService totpService,
    ICacheService cacheService,
    ICurrentUser currentUser)
    : IRequestHandler<SetupMfaQuery, Result<MfaSetupResponse>>
{
    private const string Issuer = "LauncherHero";

    public async Task<Result<MfaSetupResponse>> Handle(
        SetupMfaQuery request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
            return Error.Unauthorized("Auth.NotAuthenticated", "User is not authenticated.");

        var user = await userRepository.GetByIdAsync(currentUser.UserId.Value, cancellationToken);
        if (user is null)
            return Error.NotFound("User.NotFound", "User not found.");

        var secret = totpService.GenerateSecret();

        // Cache the pending secret for 15 minutes — confirmed by ConfirmMfa
        await cacheService.SetAsync(
            $"pro:mfa:setup:{user.Id}",
            secret,
            TimeSpan.FromMinutes(15),
            cancellationToken);

        var qrCodeUrl = totpService.GetQrCodeUrl(user.Email.Value, Issuer, secret);

        return new MfaSetupResponse(qrCodeUrl, secret);
    }
}
