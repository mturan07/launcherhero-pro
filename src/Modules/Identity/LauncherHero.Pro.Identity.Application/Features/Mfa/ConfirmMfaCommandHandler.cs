using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using LauncherHero.Pro.Identity.Domain.Repositories;
using LauncherHero.Pro.Shared.Caching;
using LauncherHero.Pro.Shared.Common;
using LauncherHero.Pro.Shared.Security;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.Mfa;

internal sealed class ConfirmMfaCommandHandler(
    IUserRepository userRepository,
    ITotpService totpService,
    ICacheService cacheService,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ConfirmMfaCommand, Result>
{
    public async Task<Result> Handle(
        ConfirmMfaCommand request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
            return Result.Failure(Error.Unauthorized("Auth.NotAuthenticated", "User is not authenticated."));

        var cacheKey = $"pro:mfa:setup:{currentUser.UserId}";
        var secret   = await cacheService.GetAsync<string>(cacheKey, cancellationToken);

        if (string.IsNullOrEmpty(secret))
            return Result.Failure(Error.Validation("Mfa.SetupExpired",
                "MFA setup has expired or was not initiated. Please start setup again."));

        if (!totpService.ValidateCode(secret, request.Code))
            return Result.Failure(Error.Validation("Mfa.InvalidCode", "The TOTP code is invalid."));

        var user = await userRepository.GetByIdAsync(currentUser.UserId.Value, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        user.EnableMfa(secret);
        await unitOfWork.CommitAsync(cancellationToken);

        // Remove the pending secret — no longer needed
        await cacheService.RemoveAsync(cacheKey, cancellationToken);

        return Result.Success();
    }
}
