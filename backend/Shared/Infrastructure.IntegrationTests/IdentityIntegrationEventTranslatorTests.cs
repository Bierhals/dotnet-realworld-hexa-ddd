using Conduit.Identity.Contracts.Events;
using Conduit.Identity.Domain.Events;
using Conduit.Identity.Infrastructure.Messaging;
using Shouldly;

namespace Conduit.Shared.Infrastructure.IntegrationTests;

/// <summary>
/// A plain unit test without a host. It lives in this project because Identity has no test project
/// for its Infrastructure layer, and this one already covers the module's messaging end to end.
/// </summary>
public sealed class IdentityIntegrationEventTranslatorTests
{
    [Fact]
    public void A_username_change_is_announced_with_the_previous_and_the_new_username()
    {
        var translated = IdentityIntegrationEventTranslator.Translate(new UsernameChangedDomainEvent("alice", "alicia"));

        translated.ShouldHaveSingleItem().ShouldBe(new UsernameChanged("alice", "alicia"));
    }

    [Fact]
    public void Other_profile_changes_stay_inside_the_module()
    {
        IdentityIntegrationEventTranslator.Translate(new EmailChangedDomainEvent("alice", "alice@example.com")).ShouldBeEmpty();
        IdentityIntegrationEventTranslator.Translate(new UserBioChangedDomainEvent("alice", "Dragon tamer")).ShouldBeEmpty();
        IdentityIntegrationEventTranslator.Translate(new NewUserRegisteredDomainEvent("alice@example.com", "alice")).ShouldBeEmpty();
    }
}
