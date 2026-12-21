using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Domain;
using Conduit.Identity.Domain.Services;
using Conduit.Identity.Domain.ValueObjects;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;

namespace Conduit.Identity.Application.Commands.AuthenticateUser;

public sealed class AuthenticateUserHandler(IUsersRepository usersRepository, UserLoginValidator loginValidator) : ICommandHandler<AuthenticateUserCommand, Guid>
{
    public Task<Result<Guid>> Handle(AuthenticateUserCommand message, CancellationToken cancellationToken) =>
        UserEmail.Create(message.Email)
            .ThenAsync(async email =>
            {
                var userResult = await usersRepository.GetByEmailAsync(email, cancellationToken);
                if (!userResult.TryGetValue(out var user, out _))
                {
                    // Do not distinguish "no user for this email" from "wrong password" — both must look
                    // like invalid credentials to the caller, otherwise login becomes a user-enumeration oracle.
                    return Error.Unauthorized("User.InvalidCredentials", "The provided credentials are invalid.");
                }

                return loginValidator.Validate(user, message.Password)
                    .Map(_ => user.Id.Value);
            });
}
