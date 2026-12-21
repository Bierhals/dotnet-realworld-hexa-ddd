using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Domain;
using Conduit.Identity.Domain.ValueObjects;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;

namespace Conduit.Identity.Application.Commands.UnfollowUser;

public sealed class UnfollowUserHandler(
    ICurrentUserAccessor currentUserAccessor,
    IUsersRepository usersRepository,
    IUserFollowsRepository userFollowsRepository,
    IUnitOfWork unitOfWork
) : ICommandHandler<UnfollowUserCommand>
{
    public Task<Result<Success>> Handle(UnfollowUserCommand message, CancellationToken cancellationToken)
    {
        var currentUserId = currentUserAccessor.GetCurrentUserId()
            ?? throw new UnauthorizedAccessException("No authenticated user.");

        return usersRepository.GetByIdAsync(UserId.From(currentUserId), cancellationToken)
            .ThenAsync(async follower =>
            {
                var target = await Username.Create(message.Username)
                    .ThenAsync(username => usersRepository.GetByUsernameAsync(username, cancellationToken));

                return await target.DoAsync(async t =>
                {
                    var userFollow = await userFollowsRepository.GetAsync(t.Id, follower.Id, cancellationToken);
                    if (userFollow is null)
                    {
                        return;
                    }

                    userFollow.Unfollow();
                    await userFollowsRepository.RemoveAsync(userFollow, cancellationToken);
                    await unitOfWork.SaveChangesAsync(cancellationToken);
                }).Then(_ => Result.Success);
            });
    }
}
