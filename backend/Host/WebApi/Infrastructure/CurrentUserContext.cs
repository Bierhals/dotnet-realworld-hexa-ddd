using System;
using System.Linq;
using System.Security.Claims;
using Conduit.Shared.Application;
using Conduit.Shared.Infrastructure;
using Microsoft.AspNetCore.Http;

namespace Conduit.Host.WebApi.Infrastructure;

public sealed class CurrentUserContext(IHttpContextAccessor httpContextAccessor)
    : ICurrentUserAccessor, ICurrentUserSetter
{
    private Guid? _userId;

    public void SetCurrentUserId(Guid userId) => _userId = userId;

    // A token whose subject is not a user id - such as one issued while the subject was still the
    // username - identifies nobody.
    public Guid? GetCurrentUserId() =>
        _userId ??= Guid.TryParse(
            httpContextAccessor.HttpContext?.User.Claims
                .FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value,
            out var userId)
            ? userId
            : null;
}
