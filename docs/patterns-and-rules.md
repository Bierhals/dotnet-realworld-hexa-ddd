# Patterns and Rules

This document covers patterns that show up across the codebase but aren't
themselves DDD tactical patterns (see [DDD Patterns](ddd-patterns.md) for
those), plus a set of cross-cutting rules that apply project-wide.

## 1. CQRS / Mediator (Commands & Queries)

**Purpose:** a single, uniform entry point for use cases. This is an
application-layer/messaging pattern, not a DDD building block — it sits one
level above the Domain layer described in [DDD Patterns](ddd-patterns.md),
and is kept **separate** from Domain Event dispatch:

| | Domain Event | Command | Query |
|---|---|---|---|
| Number of handlers | 0 to N | exactly 1 | exactly 1 |
| Timing | after a successful aggregate change | entry point of a use case | entry point of a use case |
| Return value | none (fire-and-forget) | `Result<Success>` / `Result<T>` | `Result<T>` |
| Delivery | in memory; translated into integration events at save time ([Domain Events](domain-events.md)) | synchronous, within the transaction | synchronous, usually read-only |

They are kept as separate interfaces and dispatch paths because of these
differing characteristics (cardinality, timing, error handling), even though
both share the underlying principle of "one interface per message type,
handler resolved via DI".

**Implementation**

```csharp
public interface ICommand { }
public interface ICommand<TResponse> { }
public interface IQuery<TResponse> { }

public interface ICommandHandler<TCommand> where TCommand : ICommand
{
    Task<Result<Success>> Handle(TCommand command, CancellationToken ct);
}

public interface ICommandHandler<TCommand, TResponse> where TCommand : ICommand<TResponse>
{
    Task<Result<TResponse>> Handle(TCommand command, CancellationToken ct);
}

public interface IQueryHandler<TQuery, TResponse> where TQuery : IQuery<TResponse>
{
    Task<Result<TResponse>> Handle(TQuery query, CancellationToken ct);
}

public interface ISender
{
    Task<Result<Success>> Send(ICommand command, CancellationToken ct);
    Task<Result<TResponse>> Send<TResponse>(ICommand<TResponse> command, CancellationToken ct);
    Task<Result<TResponse>> Send<TResponse>(IQuery<TResponse> query, CancellationToken ct);
}
```

All three variants (`ICommand`, `ICommand<T>`, `IQuery<T>`) consistently
return `Result<...>` — there is no difference in shape between "with" and
"without" a payload.

**Example handler**

```csharp
public sealed record PublishArticleCommand(Guid ArticleId) : ICommand<PublishArticleResult>;

public sealed class PublishArticleCommandHandler : ICommandHandler<PublishArticleCommand, PublishArticleResult>
{
    private readonly IArticleRepository _articleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public async Task<Result<PublishArticleResult>> Handle(PublishArticleCommand command, CancellationToken ct)
    {
        var article = await _articleRepository.GetByIdAsync(new ArticleId(command.ArticleId), ct);
        if (article is null)
        {
            return Error.NotFound("Article.NotFound", "Article was not found.");
        }

        if (article.Publish() is Result.Failed<Success>(var error))
        {
            return error;
        }

        await _unitOfWork.SaveChangesAsync(ct); // integration events go into the outbox here, invisibly
        return article.ToPublishResult(); // mapping to DTO, see §2 below
    }
}
```

## 2. Response Mapping (Command/Query → DTO)

**Purpose:** Application handlers **never** return Domain objects (no
`Article`, `ArticleId`, or any other Domain type leaves the Application
layer).

**Rules**
- Explicit mapping to an Application DTO before the handler returns.
- Rationale: decoupling from Domain structure, and avoiding serialization
  problems with private constructors/internal types that Domain objects
  often have on purpose.
- Simple cases: manual mapping inline in the handler, or as an extension
  method. More complex aggregates: a dedicated mapper class.

This is what keeps [Contracts](modulith-architecture.md#3-contracts-how-modules-talk-to-each-other)
DTOs and Application DTOs consistent: neither ever wraps a raw Domain type,
so a Domain refactor inside one module can't silently break another module
or an API consumer.

## 3. Further Patterns

- **Mediator** — the CQRS dispatcher in [§1](#1-cqrs--mediator-commands--queries)
  is a Mediator: callers depend only on `ISender`, not on concrete handlers,
  decoupling the caller from handler resolution/wiring.
- **Decorator** — cross-cutting behavior (e.g. wrapping a command handler in
  a database transaction) is added by wrapping the handler in another class
  implementing the same interface, rather than baking the concern into every
  handler:

  ```csharp
  public sealed class TransactionalCommandHandlerDecorator<TCommand, TResponse>(
      IUnitOfWork unitOfWork, ICommandHandler<TCommand, TResponse> inner)
      : ICommandHandler<TCommand, TResponse>
      where TCommand : ICommand<TResponse>
  {
      public async Task<Result<TResponse>> Handle(TCommand command, CancellationToken ct)
      {
          await using var transaction = await unitOfWork.BeginTransactionAsync(ct);
          var result = await inner.Handle(command, ct);
          if (result is Result.Failed<TResponse>)
          {
              await transaction.RollbackAsync(ct);
              return result;
          }
          await unitOfWork.SaveChangesAsync(ct);
          await transaction.CommitAsync(ct);
          return result;
      }
  }
  ```

- **Interceptor** — EF Core's `SaveChangesInterceptor` is deliberately **not**
  used for domain events: Wolverine's outbox has to wrap the save, and an
  interceptor runs inside it (see [Domain Events](domain-events.md)).
- **Strategy** — used wherever a behavior needs to be swappable at runtime or
  per-configuration without an `if/switch` inside Domain/Application code
  (e.g. a pluggable password-hashing or token-generation strategy behind an
  interface).

## 4. Further Rules

- **Introduce an interface or base class only for a concrete reason** — never
  as a generic abstraction "just in case" (applies equally to repositories,
  factories, domain services — see [DDD Patterns](ddd-patterns.md)).
- **Ubiquitous language over technical labeling** — no `MoneyValueObject`, no
  `ArticlePublishedEvent`; the classification comes from the
  folder/namespace, not the class name.
- **Use `Result<T>` consistently** for domain-level outcomes (business rules,
  aggregate methods, commands, queries) — exceptions stay reserved for
  programming errors and genuine technical failures (see
  [§5](#5-result-and-error)).
- **Early-exit on rule checks** — don't collect multiple errors in a chain;
  the first failing rule wins.
- **Domain stays persistence- and transaction-free** — `IUnitOfWork` is only
  ever used from the Application layer.
- **Domain objects never leave the Application layer** — always map to a DTO
  at the boundary (see [§2](#2-response-mapping-commandquery--dto)).
- **Project/root namespace naming stays consistent**: `RootNamespace` =
  `AssemblyName` = project name (see [Module Structure §1](module-structure.md#1-namespace-per-layer)).
- **The layer name is always present in the namespace**, so a layer
  violation is visible in a `using` statement before any tooling flags it.

## 5. Result and Error

`Result<T>` and `Error` live in `Conduit.Shared.Domain` and are C# 15 closed
hierarchies.

- **`Result<T>`** is either `Result.Ok<T>` or `Result.Failed<T>`. A value or an
  `Error` converts to it implicitly.
- **`Error`** is one of `ValidationError`, `NotFoundError`, `ConflictError`,
  `UnauthorizedError`, `ForbiddenError`. No other assembly can derive from it,
  so a `switch` over these kinds needs no discard arm, and a new kind that is
  not mapped fails the build (CS8509).
- **Chaining**: `Then` for a step that can fail, `Map` for a step that cannot,
  `Do` for a side effect; each with an `Async` variant.
- **Early return on failure**, one form per case:
  - With a value: `if (!result.TryGetValue(out var value, out var error)) return error;`
  - Without a value (`Result<Success>`): `if (result is Result.Failed<Success>(var error)) return error;`
  - Where the steps form a sequence, chain them with `Then` / `Map` / `Do` instead.
- **Tests** assert with `ShouldSucceed()` / `ShouldFail()` from
  `Shared.Testing` (see [Modulith Architecture](modulith-architecture.md)).

## Further Reading

- Martin Fowler, [*Mediator*](https://martinfowler.com/eaaDev/EventMediator.html) and [*Decorator*](https://en.wikipedia.org/wiki/Decorator_pattern) — the generic pattern descriptions behind [§3](#3-further-patterns).
- Microsoft Learn, [*EF Core: SaveChanges interceptors*](https://learn.microsoft.com/en-us/ef/core/logging-events-diagnostics/interceptors) — the interception mechanism, and why it does not fit the outbox flow (see [§3](#3-further-patterns)).
- Refactoring Guru, [*Design Patterns catalogue*](https://refactoring.guru/design-patterns) — reference catalogue for Mediator, Decorator, and Strategy.
