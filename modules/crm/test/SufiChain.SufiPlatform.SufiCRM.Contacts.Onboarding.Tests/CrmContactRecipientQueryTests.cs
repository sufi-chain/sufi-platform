using Shouldly;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Notifications;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding.Tests;

public class CrmContactRecipientQueryTests
{
    [Fact]
    public void ToHit_maps_email_phone_user_and_telegram()
    {
        var userId = Guid.NewGuid();
        var contact = new Contact(Guid.NewGuid(), null, "Ada Lovelace", "Ada", "Lovelace", "ada@example.com", "09120000000", userId);
        contact.SetTelegramUserId("99");

        var hit = CrmContactRecipientQuery.ToHit(contact);

        hit.ContactId.ShouldBe(contact.Id);
        hit.UserId.ShouldBe(userId);
        hit.Email.ShouldBe("ada@example.com");
        hit.PhoneNumber.ShouldBe("09120000000");
        hit.DisplayName.ShouldBe("Ada Lovelace");
        hit.FirstName.ShouldBe("Ada");
        hit.Surname.ShouldBe("Lovelace");
        hit.TelegramUserId.ShouldBe("99");
        hit.HasTelegram.ShouldBeTrue();
    }

    [Fact]
    public void Apply_filters_keyword_invitation_and_onboarding()
    {
        var invited = new Contact(Guid.NewGuid(), null, "Invited", email: "invited@example.com");
        invited.SetInvitation("token", Guid.NewGuid(), "https://example.test/i", DateTime.UtcNow.AddDays(1));
        var revoked = new Contact(Guid.NewGuid(), null, "Revoked", email: "revoked@example.com");
        revoked.SetInvitation("revoked-token", Guid.NewGuid(), "https://example.test/r", DateTime.UtcNow.AddDays(1));
        revoked.RevokeInvitation(DateTime.UtcNow);
        var onboarded = new Contact(Guid.NewGuid(), null, "Done", phoneNumber: "09121111111");
        onboarded.MarkOnboarded(DateTime.UtcNow);
        var plain = new Contact(Guid.NewGuid(), null, "Plain");
        var contacts = new[] { invited, revoked, onboarded, plain }.AsQueryable();

        var byName = CrmContactRecipientQuery.Apply(contacts, new NotificationRecipientSearchInput { Keyword = "invited@" }).ToList();
        byName.ShouldBe(new[] { invited });

        var invitedOnly = CrmContactRecipientQuery.Apply(contacts, new NotificationRecipientSearchInput { HasInvitation = true }).ToList();
        invitedOnly.ShouldBe(new[] { invited });

        var notInvited = CrmContactRecipientQuery.Apply(contacts, new NotificationRecipientSearchInput { HasInvitation = false }).ToList();
        notInvited.ShouldBe(new[] { revoked, onboarded, plain });

        var finished = CrmContactRecipientQuery.Apply(contacts, new NotificationRecipientSearchInput { IsOnboarded = true }).ToList();
        finished.ShouldBe(new[] { onboarded });
    }
}
