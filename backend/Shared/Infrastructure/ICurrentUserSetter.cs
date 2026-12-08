using System;

namespace Conduit.Shared.Infrastructure;

public interface ICurrentUserSetter
{
    public void SetCurrentUserId(Guid userId);
}
