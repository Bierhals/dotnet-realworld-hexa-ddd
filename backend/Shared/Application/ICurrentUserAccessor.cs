using System;

namespace Conduit.Shared.Application;

/// <summary>
/// The signed-in user, identified by their stable user id. The username can change, so it is never
/// used to tell who is acting.
/// </summary>
public interface ICurrentUserAccessor
{
    public Guid? GetCurrentUserId();
}
