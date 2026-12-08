using System;

namespace Conduit.Identity.Application;

public interface ITokenGenerator
{
    /// <summary>
    /// The token names the user by their id, which never changes - unlike the username, a rename
    /// does not invalidate it.
    /// </summary>
    public string CreateToken(Guid userId);
}
