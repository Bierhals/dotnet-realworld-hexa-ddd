using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;

namespace Conduit.Identity.Application.Queries.CurrentUser;

public sealed class CurrentUserHandler(ICurrentUserAccessor currentUserAccessor, IUsersReadRepository usersReadRepository, ITokenGenerator tokenGenerator) : IQueryHandler<CurrentUserQuery, User>
{
    public async Task<Result<User>> Handle(CurrentUserQuery message, CancellationToken cancellationToken)
    {
        var currentUserId = currentUserAccessor.GetCurrentUserId() ?? throw new UnauthorizedAccessException("No authenticated user.");

        return await usersReadRepository.GetByIdAsync(currentUserId, cancellationToken)
            .Do(user => user.Token = tokenGenerator.CreateToken(currentUserId));
    }
}
