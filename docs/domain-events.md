# Domain Events and Integration Events

How something that happened inside an aggregate reaches the code that reacts
to it, inside the same module or in another one. For the building block itself
(`IDomainEvent`, `DomainEvent`, `AggregateRoot.AddDomainEvent`) see
[DDD Patterns §4](ddd-patterns.md#4-domain-event). For the contract rules
between modules see
[Modulith Architecture §3](modulith-architecture.md#3-contracts-how-modules-talk-to-each-other).

## 1. Two kinds of events

| | Domain event | Integration event |
|---|---|---|
| Purpose | records a fact inside one aggregate | tells other modules about a fact |
| Lives in | `{Module}.Domain.Events` | `{Module}.Contracts.Events` |
| Naming | `{Fact}DomainEvent`, e.g. `ArticlePublishedDomainEvent` | past tense, e.g. `ArticlePublished` |
| Lifetime | in memory, from the aggregate method to the end of the save | persisted in Wolverine's outbox, delivered at least once |
| Shape | whatever the domain needs, may change at any time | a stable, serialized format other modules depend on |

Domain events are **never persisted and never sent as messages**. Their types
are free to change with the domain model. Only integration events are a
format that crosses a module boundary.

## 2. The flow

```text
Aggregate method          Unit of work (SaveChangesAsync)                     Other module
────────────────          ──────────────────────────────────────────────      ─────────────────────
AddDomainEvent(e)  ──▶    1. collect domain events from the ChangeTracker
                          2. log each one
                          3. translate each one: 0..n integration events
                          4. publish those into the outbox
                          5. clear the aggregate's domain events
                          6. SaveChangesAndFlushMessagesAsync           ──▶   handler for the
                             (entity changes + outbox rows, one                integration event
                              transaction; messages are released
                              only after the commit)
```

- **Aggregate:** raises domain events with `AddDomainEvent(...)`, only after
  its rule checks succeeded. It knows nothing about messaging.
- **Unit of work:** every module's `IUnitOfWork` implementation calls
  `IDbContextOutbox<TDbContext>.SaveChangesAndPublishIntegrationEventsAsync`
  (`Shared/Infrastructure/Messaging/IntegrationEventOutboxExtensions.cs`).
  The Application layer only calls `IUnitOfWork.SaveChangesAsync` and sees
  none of this.
- **Translator:** a module that publishes integration events passes a
  translation function, e.g.
  `ArticlesIntegrationEventTranslator.Translate`
  (`Modules/Articles/Infrastructure/Messaging`). It maps each domain event to
  zero or more integration events. A domain event without a mapping stays
  inside the module and is dropped after the save.
- **Modules without integration events** (currently `Identity` and `Tags`)
  call the overload without a translator. Their domain events are logged and
  dropped. The save still goes through the outbox, so adding the first
  integration event only takes a translator.
- **Consumer:** a handler in the consuming module's `Infrastructure`, e.g.
  `Tags/Core/Infrastructure/EventHandling/ArticleEventsHandler`. It is a
  driving adapter: it translates the integration event into a call against
  its own module's Application layer.

### Guarantees

- The change and its integration events commit **atomically**. If the save
  fails, no integration event is ever delivered.
- Delivery is **at least once and unordered**. Every consumer must be
  idempotent. The Articles events carry a `Revision` for this: a consumer
  ignores an event that is not newer than the state it already holds.
- A consumer runs in a transaction of its own. Its failure is retried and,
  in the end, dead-lettered. It never rolls back the change that announced
  the event.
- Domain events are cleared **before** the save, so saving the same tracked
  aggregate twice cannot announce the same fact twice.

### Why the unit of work and not an EF Core interceptor

Wolverine has to own the save: `SaveChangesAndFlushMessagesAsync` writes the
entity changes and the outbox rows in one transaction and only then releases
the messages. A `SaveChangesInterceptor` runs *inside* `SaveChangesAsync` and
cannot wrap it.

### Adding an integration event

1. Add the record to `{Module}.Contracts.Events`. Carry the state the
   consumers need (event-carried state transfer) and a revision, not a diff.
2. Map the domain event to it in the module's translator.
3. Handle it in the consuming module's `Infrastructure`.
4. Cover the mapping with a unit test and the end-to-end path with an
   integration test (see `Shared/Infrastructure.IntegrationTests`).

## 3. Possible extensions

Neither extension is implemented today: no current use case needs a
follow-up step inside its own module. Add one when the first real need
appears, not in advance.

### 3.1 Synchronous in-module handlers

**For:** follow-up steps that must be consistent with the current action,
e.g. a second aggregate of the same module that has to change together with
the first.

**How:** the unit of work dispatches each domain event to the module's
in-process handlers **before** it translates and saves, for example through
an `IDomainEventHandler<TEvent>` resolved from DI. The handlers change
aggregates tracked by the same `DbContext`. Events they raise in turn are
dispatched in the same loop until none are left. Only then do translation
and `SaveChangesAndFlushMessagesAsync` run.

**Consequences:**

- Everything runs in the **same transaction**. A handler that fails rolls
  back the whole action, and the caller sees the error.
- Handlers stay inside the module and are never visible to other modules.
- Keep them few and fast: they add to the latency of the request and widen
  the transaction. A step that does not have to be consistent with the action
  belongs in 3.2.

### 3.2 Asynchronous in-module actions

**For:** follow-up steps that are independent of the current action, e.g.
writing a log entry or an audit record after an article was published,
sending a notification, or updating a read model of the same module.

**How:** the translator also returns a **module-internal message**: a record
in the module's `Infrastructure`, not in `Contracts`, so no other module may
depend on it. (It has to be `public` all the same: Wolverine generates the
handler code against it.) It goes into the outbox in the same transaction as the change.
A handler in the same module's `Infrastructure` handles it through
Wolverine, like a consumer of an integration event.

```csharp
// Modules/Articles/Infrastructure/Messaging
public sealed record LogArticlePublished(Guid ArticleId, string Slug, string Author);

ArticlePublishedDomainEvent published =>
[
    new ArticlePublished(ToSnapshot(published.Article)),
    new LogArticlePublished(published.Article.ArticleId, published.Article.Slug, published.Article.Author),
],
```

**Consequences:**

- The action is committed before the follow-up runs. The follow-up runs in a
  transaction of its own and cannot roll the action back.
- Delivery is at least once with retries: the handler **must be idempotent**.
- A follow-up that eventually fails ends in the dead-letter queue. It needs
  monitoring like any other message.
- The message is persisted, so it is a serialized format, even though only
  the module itself reads it. Keep it small and change it like a contract:
  messages that are still in the outbox during a deployment must still be
  readable.
