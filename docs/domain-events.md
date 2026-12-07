# Domain Events and Integration Events

How a fact raised inside an aggregate reaches the code that reacts to it.

## 1. Two kinds of events

| | Domain event | Integration event |
|---|---|---|
| Purpose | records a fact inside one aggregate | tells other modules about a fact |
| Lives in | `{Module}.Domain.Events` | `{Module}.Contracts.Events`, implements `IIntegrationEvent` |
| Naming | `ArticlePublishedDomainEvent` | `ArticlePublished` |
| Lifetime | in memory, until the unit of work has saved | persisted in Wolverine's outbox, delivered at least once |
| Shape | free to change with the domain model | a stable format other modules depend on |

Domain events are never persisted and never sent as messages.

## 2. The flow

```text
Aggregate                 Unit of work (SaveChangesAsync)                  Other module
AddDomainEvent(e)  ──▶    translate each domain event                ──▶   handler for the
                          → 0..n integration events into the outbox        integration event
                          → save change + outbox in one transaction
```

- **Aggregate** raises domain events with `AddDomainEvent(...)` after its rule
  checks succeeded. It knows nothing about messaging.
- **Unit of work** of every module calls
  `SaveChangesAndPublishIntegrationEventsAsync`
  (`Shared/Infrastructure/Messaging`). The Application layer only calls
  `IUnitOfWork.SaveChangesAsync`.
- **Translator**: each module has a `{Module}IntegrationEventTranslator`. It
  decides which domain events other modules hear about and builds the
  integration event, which may carry more than the domain event (Articles
  sends a full `ArticleSnapshot`). A domain event without a case stays inside
  the module. Identity and Tags publish nothing yet; their translators return
  no events.
- **Consumer**: a handler in the consuming module's `Infrastructure` calls a
  command of its own Application layer, e.g. Tags' `ArticleEventsHandler`.

Everything a module does with messages lives in `Infrastructure/Messaging/`:
the translator (outgoing) and the handlers (incoming). The registration stays
next to it in `{Module}MessagingExtensions`.

### Guarantees

- The change and its integration events commit atomically. A failed save
  delivers nothing.
- Delivery is at least once and unordered, so consumers must be idempotent.
  The Articles events carry a `Revision` for this.
- A consumer runs in a transaction of its own. Its failure is retried and
  finally dead-lettered; it never rolls back the change that announced it.

Only integration events can reach the outbox: the translator returns
`IIntegrationEvent`, so a domain event does not compile there.
`MessagingArchitectureTests` checks that every message a module handles is an
integration event.

This is done in the unit of work and not in an EF Core `SaveChangesInterceptor`
because Wolverine has to wrap the save, and an interceptor runs inside it.

### Logging and personal data

The unit of work logs each domain event with its properties. Properties marked
`[PersonalData]` (`Shared.Domain`) are written as `*****`. Mark email
addresses, free text and images; pseudonymous identifiers such as usernames and
ids stay readable.

### Adding an integration event

1. Add a record implementing `IIntegrationEvent` to `{Module}.Contracts.Events`.
   Carry the state consumers need and a revision, not a diff.
2. Add a case to the module's translator and a unit test for it.
3. Handle it in the consuming module's `Infrastructure/Messaging/`.

## 3. Possible extensions

Not implemented: no use case needs them yet.

- **Synchronous in-module handlers**, for follow-up steps that must be
  consistent with the action. The unit of work would dispatch domain events
  to in-module handlers before it translates and saves. They run in the same
  transaction; a failure rolls back the whole action.
- **Asynchronous in-module actions**, for follow-up steps that are independent
  of the action, such as logging or notifying after an article was published.
  The translator would also return a module-internal message (in
  `Infrastructure`, not `Contracts`), handled in the same module through the
  outbox. Retries apply, so the handler must be idempotent. The message would
  need its own marker interface, and `MessagingArchitectureTests` would have
  to accept it.
