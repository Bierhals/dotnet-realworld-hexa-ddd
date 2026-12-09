using Conduit.Articles.Domain;
using Conduit.Shared.Application;
using Conduit.Shared.Domain;

namespace Conduit.Articles.Application;

internal static class CurrentUser
{
    public static Result<UserId> Resolve(ICurrentUserAccessor currentUserAccessor) =>
        currentUserAccessor.GetCurrentUserId() is { } userId
            ? UserId.From(userId)
            : Error.Unauthorized("Article.NotAuthenticated", "This action requires an authenticated user.");
}
