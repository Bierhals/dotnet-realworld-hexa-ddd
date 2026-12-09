using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Domain;
using Conduit.Identity.Domain.ValueObjects;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;

namespace Conduit.Identity.Application.Commands.FollowUser;

public sealed class FollowUserHandler(
    ICurrentUserAccessor currentUserAccessor,
    IUsersRepository usersRepository,
    IUserFollowsRepository userFollowsRepository,
    IUnitOfWork unitOfWork
) : ICommandHandler<FollowUserCommand>
{
    public Task<Result<Success>> Handle(FollowUserCommand message, CancellationToken cancellationToken)
    {
        var currentUserId = currentUserAccessor.GetCurrentUserId()
            ?? throw new UnauthorizedAccessException("No authenticated user.");

        return usersRepository.GetByIdAsync(UserId.From(currentUserId), cancellationToken)
            .ThenAsync(async follower =>
            {
                var target = await Username.Create(message.Username)
                    .ThenAsync(username => usersRepository.GetByUsernameAsync(username, cancellationToken));

                return await target.ThenAsync(async t =>
                {
                    if (await userFollowsRepository.ExistsAsync(t.Id, follower.Id, cancellationToken))
                    {
                        return Result.Success;
                    }

                    return await UserFollow.Create(t.Id, follower.Id)
                        .DoAsync(userFollow => userFollowsRepository.AddAsync(userFollow, cancellationToken))
                        .DoAsync(_ => unitOfWork.SaveChangesAsync(cancellationToken))
                        .Then(_ => Result.Success);
                });
            });
    }
}
