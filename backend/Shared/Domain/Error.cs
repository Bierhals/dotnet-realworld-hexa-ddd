namespace Conduit.Shared.Domain;

/// <summary>
/// An expected failure. The derived type is the kind of failure. A <c>switch</c> that misses a
/// kind fails the build.
/// </summary>
public closed record Error(string Code, string Description)
{
    public static Error Validation(string code, string description) => new ValidationError(code, description);

    public static Error NotFound(string code, string description) => new NotFoundError(code, description);

    public static Error Conflict(string code, string description) => new ConflictError(code, description);

    public static Error Unauthorized(string code, string description) => new UnauthorizedError(code, description);

    public static Error Forbidden(string code, string description) => new ForbiddenError(code, description);
}

public sealed record ValidationError(string Code, string Description) : Error(Code, Description);

public sealed record NotFoundError(string Code, string Description) : Error(Code, Description);

public sealed record ConflictError(string Code, string Description) : Error(Code, Description);

public sealed record UnauthorizedError(string Code, string Description) : Error(Code, Description);

public sealed record ForbiddenError(string Code, string Description) : Error(Code, Description);
