# Domain Events and Integration Events

How a fact raised inside an aggregate reaches the code that reacts to it.

## 1. Two kinds of events

| | Domain event | Integration event |
|---|---|---|
| Purpose | records a fact inside one aggregate | tells other modules about a fact |
| Lives in | `{Module}.Domain.Events` | `{Module}.Contracts.Events`, implements `IIntegrationEvent` |
| Naming | `ArticlePublishedDomainEvent` | `ArticlePublished` |
| Lifetime | in memory, until the unit of work has saved; with a registered reaction also in the outbox, delivered at least once to a local queue | persisted in Wolverine's outbox, delivered at least once |
| Shape | free to change with the domain model, see [§3](#3-reacting-within-the-module) for events with a reaction | a stable format other modules depend on |
| Reaches | its own module only | other modules |

A domain event never leaves its module. Most stay in memory; only those the
module itself reacts to asynchronously go through the outbox.

## 2. The flow

```text
Aggregate                 Unit of work (SaveChangesAsync)                  Reacting code
AddDomainEvent(e)  ──▶    translate each domain event                ──▶   other module: handler for
                          → 0..n integration events into the outbox        the integration event
                          domain event with a registered reaction    ──▶   same module: its reactions,
                          → the domain event itself into the outbox        via a local queue
                          → save change + outbox in one transaction
```

- **Aggregate** raises domain events with `AddDomainEvent(...)` after its rule
  checks succeeded. It knows nothing about messaging.
- **Unit of work** of every module calls
  `SaveChangesAndPublishEventsAsync`
  (`Shared/Infrastructure/Messaging`). The Application layer only calls
  `IUnitOfWork.SaveChangesAsync`.
- **Translator**: each module has a `{Module}EventTranslator`. It
  decides which domain events other modules hear about and builds the
  integration event, which may carry more than the domain event (Articles
  sends a full `ArticleSnapshot`). A domain event without a case stays inside
  the module. Identity and Tags publish nothing yet; their translators return
  no events.
- **Consumer**: a handler in the consuming module's `Infrastructure` calls a
  command of its own Application layer, e.g. Tags' `ArticleEventsHandler`.
- **Reaction** within the module: see [§3](#3-reacting-within-the-module).

Everything a module does with messages lives in `Infrastructure/Messaging/`:
the translator (outgoing) and the Wolverine handlers (incoming). The registration stays
next to it in `{Module}MessagingExtensions`.

### Guarantees

- The change and its integration events commit atomically. A failed save
  delivers nothing.
- Delivery is at least once and unordered, so consumers must be idempotent.
  The Articles events carry a `Revision` for this.
- A consumer runs in a transaction of its own. Its failure is retried and
  finally dead-lettered; it never rolls back the change that announced it.

Only integration events can reach another module: the translator returns
`IIntegrationEvent`, so a domain event does not compile there.
`MessagingArchitectureTests` checks that every message a module handles is an
integration event or one of its own domain events, and that domain events are
only delivered to local queues.

This is done in the unit of work and not in an EF Core `SaveChangesInterceptor`
because Wolverine has to wrap the save, and an interceptor runs inside it.

### Logging

The unit of work logs each domain event with type, id and time at
`Information`. The payload can hold personal data such as an email address, so
it is only logged at `Debug`, for diagnosis.

### Adding an integration event

1. Add a record implementing `IIntegrationEvent` to `{Module}.Contracts.Events`.
   Carry the state consumers need and a revision, not a diff.
2. Add a case to the module's translator and a unit test for it.
3. Handle it in the consuming module's `Infrastructure/Messaging/`.

## 3. Reacting within the module

Some follow-up steps belong to the same module but not to the same
transaction. Example: the comments and favorites of a deleted article are
aggregates of their own and are removed after the deletion is committed.
Such a step reacts to the domain event directly; the module needs no extra
event type for it.

```text
Article.Delete()                         ArticlesUnitOfWork                  local queue
AddDomainEvent(ArticleDeletedDomainEvent) ─▶ subscribed? → into the outbox ─▶ ArticleDomainEventsHandler
                                                                              → DomainEventDispatcher
                                                                              → RemoveCommentsOnArticleDeleted
                                                                              → RemoveFavoritesOnArticleDeleted
```

- **Reaction** (`Application/DomainEventHandlers/{Event}/`): implements
  `IDomainEventHandler<TEvent>` from `Shared.Application`, is named after what
  it does (`{Action}On{Event}`) and commits through the module's
  `IUnitOfWork`. It throws on failure.
- **Registration**: `services.AddDomainEventHandler<TEvent, THandler>()` in
  `Add{Module}Application()`. This also subscribes the event type: the unit of
  work puts a domain event into the outbox only if a reaction is registered
  for it (`DomainEventSubscriptions`).
- **Adapter** (`Infrastructure/Messaging/{Module}DomainEventsHandler`): one
  Wolverine handler method per subscribed event type, which hands the event to
  `DomainEventDispatcher`. It is `[NonTransactional]` because the reactions
  commit through the unit of work. Wolverine stays out of the Application
  layer.
- **Routing**: no publishing rule is needed. Wolverine routes a message it
  handles itself to a durable local queue. Domain events must never get a rule
  to an external transport.

### Guarantees and rules

- The change and the domain event commit atomically, as for integration events.
- Delivery is at least once. A reaction must be idempotent.
- The reactions to one event run one after the other in one message. If one
  fails, the message is retried as a whole and the others run again.
- A domain event with a reaction is persisted for the short time it waits in
  the outbox. Changing its shape incompatibly needs an empty local queue at
  deployment. `DomainEvent.Id` and `OccurredOnUtc` are `init` so that they
  survive deserialization.
- `MessagingArchitectureTests` checks that every subscribed event has an
  adapter, that every handled domain event has a reaction, that a domain event
  is only handled by its own module, and that it only goes to local queues.

### Adding a reaction

1. Add the `IDomainEventHandler<TEvent>` implementation and its unit tests.
2. Register it with `AddDomainEventHandler<TEvent, THandler>()`.
3. If the event type has no adapter method yet, add one to
   `{Module}DomainEventsHandler`.

## 4. Possible extension

Not implemented: no use case needs it yet.

- **Synchronous in-module handlers**, for follow-up steps that must be
  consistent with the action. The unit of work would dispatch domain events
  to in-module handlers before it translates and saves. They run in the same
  transaction; a failure rolls back the whole action.
