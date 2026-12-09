using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Domain;
using Conduit.Identity.Domain.Services;
using Conduit.Identity.Domain.ValueObjects;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;

namespace Conduit.Identity.Application.Commands.RegisterUser;

public sealed class RegisterUserHandler(IUnitOfWork unitOfWork, IUsersRepository usersRepository, UniqueUserEmailValidator uniqueEmailValidator, UniqueUsernameValidator uniqueUsernameValidator, IPasswordHasher passwordHasher) : ICommandHandler<RegisterUserCommand, Guid>
{
    public Task<Result<Guid>> Handle(RegisterUserCommand message, CancellationToken cancellationToken) =>
        ValidateEmailAsync(message.Email, cancellationToken)
            .ThenAsync(email => ValidateUsernameAsync(message.Username, cancellationToken)
                .ThenAsync(username => CreateUserAsync(email, username, message.Password, cancellationToken)));

    private Task<Result<UserEmail>> ValidateEmailAsync(string email, CancellationToken cancellationToken) =>
        UserEmail.Create(email)
            .ThenAsync(async newEmail => await uniqueEmailValidator.IsUniqueAsync(newEmail, ct: cancellationToken).Map(_ => newEmail));

    private Task<Result<Username>> ValidateUsernameAsync(string username, CancellationToken cancellationToken) =>
        Username.Create(username)
            .ThenAsync(async newUsername => await uniqueUsernameValidator.IsUniqueAsync(newUsername, ct: cancellationToken).Map(_ => newUsername));

    private async Task<Result<Guid>> CreateUserAsync(UserEmail email, Username username, string password, CancellationToken cancellationToken)
    {
        var user = User.RegisterNewUser(email, username, passwordHasher.Hash(password));

        await usersRepository.AddAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return user.Id.Value;
    }
}
