using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using LauncherHero.Pro.Identity.Domain.Entities;
using LauncherHero.Pro.Identity.Domain.Repositories;
using LauncherHero.Pro.Shared.Common;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.Register;

internal sealed class RegisterUserCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork) : IRequestHandler<RegisterUserCommand, Result<RegisterUserResponse>>
{
    public async Task<Result<RegisterUserResponse>> Handle(
        RegisterUserCommand request,
        CancellationToken cancellationToken)
    {
        if (await userRepository.ExistsByEmailAsync(request.Email, cancellationToken))
            return Error.Conflict("User.EmailTaken", $"Email '{request.Email}' is already registered.");

        var passwordHash = passwordHasher.Hash(request.Password);
        var userResult = User.Create(request.Email, passwordHash, request.FirstName, request.LastName);

        if (userResult.IsFailure)
            return userResult.Error;

        var user = userResult.Value;
        await userRepository.AddAsync(user, cancellationToken);

        // Interceptor captures DomainEvents and writes OutboxMessages atomically
        await unitOfWork.CommitAsync(cancellationToken);

        return new RegisterUserResponse(user.Id, user.Email.Value);
    }
}
