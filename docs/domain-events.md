# Domain Events and Integration Events

How a fact raised inside an aggregate reaches the code that reacts to it.

## 1. Two kinds of events

| | Domain event | Integration event |
|---|---|---|
| Purpose | records a fact inside one aggregate | tells other modules about a fact |
| Lives in | `{Module}.Domain.Events` | `{Module}.Contracts.Events`, implements `IIntegrationEvent` |
| Naming | `ArticlePublishedDomainEvent` | `ArticlePublished` |
| Lifetime | in memory; in the outbox only if it has a handler ([§3](#3-reacting-within-the-module)) | persisted in Wolverine's outbox, delivered at least once |
| Shape | free to change with the domain model | a stable format other modules depend on |
| Reaches | its own module only | other modules |

## 2. The flow

```text
Aggregate              Unit of work (SaveChangesAsync)               Reacting code
AddDomainEvent(e) ──▶  integration events → outbox             ──▶   other module
                       domain event with handler → outbox      ──▶   same module, local queue
                       save change + outbox in one transaction
```

- **Aggregate** raises domain events with `AddDomainEvent(...)` after its rule
  checks succeeded. It knows nothing about messaging.
- **Unit of work** of every module calls `SaveChangesAndPublishEventsAsync`
  (`Shared/Infrastructure/Messaging`). The Application layer only calls
  `IUnitOfWork.SaveChangesAsync`.
- **Translator**: each module has a `{Module}IntegrationEventTranslator`. It decides
  which domain events other modules hear about and builds the integration
  event, which may carry more than the domain event (Articles
  sends a full `ArticleSnapshot`). A domain event without a case stays inside
  the module. Identity and Tags publish nothing yet; their translators return
  no events.
- **Consumer**: a Wolverine handler in the consuming module's
  `Infrastructure` calls a command of its own Application layer, e.g. Tags'
  `ArticleEventsConsumer`.
- **Domain event handler**: code in the same module that reacts to a domain
  event, see [§3](#3-reacting-within-the-module).

Everything a module does with messages lives in `Infrastructure/Messaging/`:
the translator (outgoing) and the Wolverine handlers (incoming). The
registration stays next to it in `{Module}MessagingExtensions`.

### Guarantees

- The change and its integration events commit atomically. A failed save
  delivers nothing.
- Delivery is at least once and unordered, so consumers must be idempotent.
  The Articles events carry a `Revision` for this.
- A consumer runs in a transaction of its own. Its failure is retried and
  finally dead-lettered; it never rolls back the change that announced it.

Only integration events can reach another module: the translator returns
`IIntegrationEvent`, so a domain event does not compile there.
`MessagingArchitectureTests` checks that a module only handles integration
events and its own domain events.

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

Some follow-up steps stay in the module but need not share the transaction.
Example: when an article is deleted, its comments and favorites are removed
afterwards. They are aggregates of their own without a foreign key to the
article, so the database does not cascade. Such a step handles the domain event
itself; no extra event type is needed.

```text
Article.Delete()       unit of work                  local queue
ArticleDeleted-   ──▶  handler registered?     ──▶   ArticleDomainEventsConsumer
DomainEvent            yes: event into outbox        → RemoveCommentsWhenArticleDeleted
                                                     → RemoveFavoritesWhenArticleDeleted
```

| Role | Type | Lives in |
|---|---|---|
| Domain event handler | implements `IDomainEventHandler<TEvent>`, named `{Action}When{Event}` | `{Module}.Application.DomainEventHandlers.{Event}` |
| Registration | `AddDomainEventHandler<TEvent, THandler>()` in `Add{Module}Application()` | `Shared.Application.DomainEvents` |
| Registry | `DomainEventHandlerRegistry`: event types with a handler, one for the whole host | `Shared.Application.DomainEvents` |
| Consumer | Wolverine handler with one method per event type, `{Module}DomainEventsConsumer` | `{Module}.Infrastructure.Messaging` |
| Dispatcher | `DomainEventDispatcher`: calls the handlers of one event | `Shared.Infrastructure.Messaging` |

- A domain event handler saves through `IUnitOfWork` and throws on failure.
- The unit of work puts an event into the outbox only if the registry has a
  handler for its type.
- The consumer is `[NonTransactional]` and keeps Wolverine out of the
  Application layer.
- The host calls `AddDomainEventMessaging()` once in its Wolverine setup. It
  registers the registry and the dispatcher.
- Routing: none to configure. Wolverine sends a message it handles itself to a
  durable local queue. Never route a domain event to RabbitMQ.
- Wolverine's handler code is pre-generated in `Host/WebApi/Internal/Generated`.
  Outside `Development`, the host fails to start if it is missing or stale.

### Guarantees and rules

- The change and the domain event commit together.
- Delivery is at least once, so a handler must be idempotent.
- The handlers of one event run in one message. If one fails, all run again.
- While in the outbox, the event is stored as JSON. Deploy an incompatible
  change to its shape only when the local queue is empty.
- `MessagingArchitectureTests` checks that
  - every registered handler has a consumer method, and vice versa,
  - a domain event is only handled by its own module,
  - a domain event only goes to local queues.

### Adding a domain event handler

1. Write the `IDomainEventHandler<TEvent>` and its unit tests.
2. Register it with `AddDomainEventHandler<TEvent, THandler>()`.
3. Add a consumer method for the event type, unless one exists.
4. Regenerate the handler code (see `CLAUDE.md`, Commands).

## 4. Possible extension

Not implemented: no use case needs it yet.

- **Synchronous in-module handlers**, for follow-up steps that must be
  consistent with the action. The unit of work would dispatch domain events
  to in-module handlers before it translates and saves. They run in the same
  transaction; a failure rolls back the whole action.
