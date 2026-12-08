using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Conduit.Articles.Application;
using Conduit.Articles.Infrastructure;
using Conduit.Identity.Application;
using Conduit.Identity.Infrastructure;
using Conduit.Shared.Application.DomainEvents;
using Conduit.Shared.Contracts;
using Conduit.Shared.Domain;
using Conduit.Shared.Infrastructure.Messaging;
using Conduit.Tags.Core.Application;
using Conduit.Tags.Core.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shouldly;
using Wolverine;
using Wolverine.Runtime.Handlers;

namespace Conduit.Shared.Infrastructure.IntegrationTests;

/// <summary>
/// The translator's signature keeps domain events out of the cross-module path at compile time, but
/// nothing stops a module from publishing any message through IMessageBus directly. A message only
/// travels if some module handles it, so checking every handled message type closes that gap. A
/// domain event may only travel within its own module, through a local queue.
/// </summary>
[Collection(WolverineHostCollection.Name)]
public sealed class MessagingArchitectureTests : IAsyncLifetime
{
    private IHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        // All modules' application and messaging, as the host wires it
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Services.AddIdentityApplication()
            .AddTagsApplication()
            .AddArticlesApplication();
        builder.UseWolverine(options =>
        {
            options.AddDomainEventMessaging();
            options.AddIdentityMessaging(useRabbitMq: false)
                .AddTagsMessaging(useRabbitMq: false)
                .AddArticlesMessaging(useRabbitMq: false);
        });

        _host = builder.Build();
        await _host.StartAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync(TestContext.Current.CancellationToken);
        _host.Dispose();
    }

    [Fact]
    public void Every_message_a_module_handles_is_an_integration_event_or_a_domain_event()
    {
        // Act
        var messageTypes = ModuleChains().Select(chain => chain.MessageType).ToArray();

        // Assert
        messageTypes.ShouldNotBeEmpty();
        messageTypes.ShouldAllBe(type =>
            typeof(IIntegrationEvent).IsAssignableFrom(type) || typeof(IDomainEvent).IsAssignableFrom(type));
    }

    [Fact]
    public void A_domain_event_is_only_handled_by_the_module_that_raises_it()
    {
        // Act
        var handlers = ModuleChains()
            .Where(chain => typeof(IDomainEvent).IsAssignableFrom(chain.MessageType))
            .SelectMany(chain => chain.Handlers.Select(handler => (chain.MessageType, handler.HandlerType)))
            .ToArray();

        // Assert
        handlers.ShouldNotBeEmpty();
        handlers.ShouldAllBe(pair => ModuleOf(pair.MessageType) == ModuleOf(pair.HandlerType));
    }

    /// <remarks>
    /// The host runs without RabbitMQ here. A routing rule to RabbitMQ that only applies when it is
    /// configured would therefore not make this test fail.
    /// </remarks>
    [Fact]
    public void A_domain_event_is_only_ever_delivered_to_a_local_queue()
    {
        // Arrange
        var bus = _host.Services.GetRequiredService<IMessageBus>();

        // Act - routing only looks at the message type, so an empty instance is enough
        var destinations = ModuleChains()
            .Where(chain => typeof(IDomainEvent).IsAssignableFrom(chain.MessageType))
            .SelectMany(chain => bus.PreviewSubscriptions(RuntimeHelpers.GetUninitializedObject(chain.MessageType)))
            .Select(envelope => envelope.Destination!)
            .ToArray();

        // Assert
        destinations.ShouldNotBeEmpty();
        destinations.ShouldAllBe(destination => destination.Scheme == "local");
    }

    [Fact]
    public void Every_domain_event_with_a_registered_handler_has_a_consumer()
    {
        // Arrange
        var registered = _host.Services.GetRequiredService<DomainEventHandlerRegistry>().EventTypes;

        // Act
        var consumed = ModuleChains().Select(chain => chain.MessageType);

        // Assert - without one, the unit of work would put the event into the outbox and Wolverine
        // would drop it for lack of a route.
        registered.ShouldNotBeEmpty();
        registered.Except(consumed).ShouldBeEmpty();
    }

    [Fact]
    public void Every_consumed_domain_event_has_a_registered_handler()
    {
        // Arrange
        var registered = _host.Services.GetRequiredService<DomainEventHandlerRegistry>().EventTypes;

        // Act
        var consumed = ModuleChains()
            .Select(chain => chain.MessageType)
            .Where(type => typeof(IDomainEvent).IsAssignableFrom(type))
            .ToArray();

        // Assert - without one, the unit of work would never put the event into the outbox.
        consumed.ShouldNotBeEmpty();
        consumed.Except(registered).ShouldBeEmpty();
    }

    // Wolverine handles messages of its own (agent commands and the like), which are not ours to check.
    private HandlerChain[] ModuleChains() =>
        [.. _host.Services.GetRequiredService<HandlerGraph>().Chains
            .Where(chain => chain.MessageType.Namespace?.StartsWith("Conduit.", StringComparison.Ordinal) == true)];

    // By the namespace convention Conduit.{Module}.…; for Conduit.Shared.… this returns "Shared".
    private static string ModuleOf(Type type) => type.Namespace!.Split('.')[1];
}
