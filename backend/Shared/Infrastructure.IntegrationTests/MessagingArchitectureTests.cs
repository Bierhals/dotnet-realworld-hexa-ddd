using System;
using System.Linq;
using System.Threading.Tasks;
using Conduit.Articles.Infrastructure;
using Conduit.Identity.Infrastructure;
using Conduit.Shared.Contracts;
using Conduit.Tags.Core.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shouldly;
using Wolverine;
using Wolverine.Runtime.Handlers;

namespace Conduit.Shared.Infrastructure.IntegrationTests;

/// <summary>
/// The translator's signature keeps domain events out of the outbox at compile time, but nothing
/// stops a module from publishing one through IMessageBus directly. A message only travels if some
/// module handles it, so checking every handled message type closes that gap.
/// </summary>
[Collection(WolverineHostCollection.Name)]
public sealed class MessagingArchitectureTests
{
    [Fact]
    public async Task Every_message_a_module_handles_is_an_integration_event()
    {
        // Arrange - all modules' messaging, as the host wires it
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.UseWolverine(options =>
        {
            options.AddIdentityMessaging(useRabbitMq: false)
                .AddTagsMessaging(useRabbitMq: false)
                .AddArticlesMessaging(useRabbitMq: false);
        });

        using var host = builder.Build();
        await host.StartAsync(TestContext.Current.CancellationToken);

        try
        {
            // Act
            var messageTypes = host.Services.GetRequiredService<HandlerGraph>().Chains
                .Select(chain => chain.MessageType)
                .Where(IsModuleType)
                .ToArray();

            // Assert
            messageTypes.ShouldNotBeEmpty();
            messageTypes.ShouldAllBe(type => typeof(IIntegrationEvent).IsAssignableFrom(type));
        }
        finally
        {
            await host.StopAsync(TestContext.Current.CancellationToken);
        }
    }

    // Wolverine handles messages of its own (agent commands and the like), which are not ours to check.
    private static bool IsModuleType(Type type) =>
        type.Namespace?.StartsWith("Conduit.", StringComparison.Ordinal) == true;
}
