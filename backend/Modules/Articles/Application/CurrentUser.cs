using Conduit.Articles.Domain;
using Conduit.Shared.Application;
using ErrorOr;

namespace Conduit.Articles.Application;

internal static class CurrentUser
{
    public static ErrorOr<UserId> Resolve(ICurrentUserAccessor currentUserAccessor) =>
        currentUserAccessor.GetCurrentUserId() is { } userId
            ? UserId.From(userId)
            : Error.Unauthorized("Article.NotAuthenticated", "This action requires an authenticated user.");
}
