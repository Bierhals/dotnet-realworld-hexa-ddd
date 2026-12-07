using Conduit.Shared.Domain;
using Conduit.Shared.Infrastructure.Messaging;
using Shouldly;

namespace Conduit.Shared.Infrastructure.IntegrationTests;

public sealed class DomainEventLogFormatterTests
{
    [Fact]
    public void Personal_data_is_masked_and_everything_else_is_written()
    {
        var domainEvent = new ContactChanged("the-user", "someone@example.com");

        var formatted = DomainEventLogFormatter.Format(domainEvent);

        formatted.ShouldStartWith("ContactChanged { ");
        formatted.ShouldContain("Username = the-user");
        formatted.ShouldContain($"Email = {DomainEventLogFormatter.Mask}");
        formatted.ShouldContain($"Id = {domainEvent.Id}");
        formatted.ShouldNotContain("someone@example.com");
    }

    private sealed record ContactChanged(string Username, [property: PersonalData] string Email) : DomainEvent;
}
