using Shouldly;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding.Tests;

/// <summary>
/// HDL-19. A resent invitation must be active. CRM-09 greeting must not be empty when first name is missing.
/// </summary>
public class ContactInvitationResendTests
{
    [Fact]
    public void SetInvitation_clears_revoke_so_the_new_link_is_active()
    {
        var contact = new Contact(Guid.NewGuid(), null, "Acme");
        contact.SetInvitation("old-token", Guid.NewGuid(), "https://s.example/old", DateTime.UtcNow.AddDays(7));
        contact.RevokeInvitation(DateTime.UtcNow);
        contact.IsInvitationActive(DateTime.UtcNow).ShouldBeFalse();

        contact.SetInvitation("new-token", Guid.NewGuid(), "https://s.example/new", DateTime.UtcNow.AddDays(7));
        contact.IsInvitationActive(DateTime.UtcNow).ShouldBeTrue();
        contact.InvitationToken.ShouldBe("new-token");
        contact.InvitationSentAt.ShouldBeNull();
    }

    [Fact]
    public void Greeting_uses_display_name_when_first_name_is_empty()
    {
        InvitationGreeting.Resolve(null, "Smith", "Acme Desk").ShouldBe("Acme Desk");
        InvitationGreeting.Resolve("Ada", "Smith", "Acme Desk").ShouldBe("Ada");
        InvitationGreeting.Resolve(null, "Smith", null).ShouldBe("Smith");
    }
}
