using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Features;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding.Tests;

public class ChannelSenderContactMatcherTests
{
    [Fact]
    public async Task Feature_off_does_not_create_a_contact()
    {
        var fixture = new Fixture(enabled: false);

        var result = await fixture.Matcher.MatchOrCreateAsync(new MatchChannelSenderContactInput
        {
            Email = "ada@example.com",
            DisplayName = "Ada"
        });

        result.ShouldBeNull();
        await fixture.Contacts.DidNotReceiveWithAnyArgs().InsertAsync(default!, default, default);
        await fixture.Events.DidNotReceiveWithAnyArgs().PublishAsync(default(ContactCreatedEto)!, default, default);
    }

    [Fact]
    public async Task Existing_email_matches_without_a_second_contact()
    {
        var fixture = new Fixture(enabled: true);
        var existing = new Contact(Guid.NewGuid(), fixture.TenantId, "Ada", email: "Ada@Example.com");
        fixture.Contacts.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var email = call.Arg<string>();
                return string.Equals(email, "Ada@Example.com", StringComparison.OrdinalIgnoreCase) ? existing : null;
            });

        var result = await fixture.Matcher.MatchOrCreateAsync(new MatchChannelSenderContactInput
        {
            Email = "ada@example.com",
            TelegramUserId = "99",
            DisplayName = "Ada"
        });

        result.ShouldNotBeNull();
        result.Id.ShouldBe(existing.Id);
        result.Created.ShouldBeFalse();
        result.TelegramUserId.ShouldBe("99");
        existing.TelegramUserId.ShouldBe("99");
        await fixture.Contacts.DidNotReceiveWithAnyArgs().InsertAsync(default!, default, default);
        await fixture.Contacts.Received(1).UpdateAsync(existing, true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Email_match_does_not_replace_a_different_telegram_user_id()
    {
        var fixture = new Fixture(enabled: true);
        var existing = new Contact(Guid.NewGuid(), fixture.TenantId, "Ada", email: "ada@example.com");
        existing.SetTelegramUserId("88");
        fixture.Contacts.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(existing);

        var result = await fixture.Matcher.MatchOrCreateAsync(new MatchChannelSenderContactInput
        {
            Email = "ada@example.com",
            TelegramUserId = "99"
        });

        result.ShouldNotBeNull();
        result.TelegramUserId.ShouldBe("88");
        existing.TelegramUserId.ShouldBe("88");
        await fixture.Contacts.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default);
    }

    [Fact]
    public async Task Unknown_email_creates_one_contact_and_the_second_call_reuses_it()
    {
        var fixture = new Fixture(enabled: true);
        var store = new List<Contact>();
        fixture.Contacts.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => store.FirstOrDefault(contact =>
                string.Equals(contact.Email, call.Arg<string>(), StringComparison.OrdinalIgnoreCase)));
        fixture.Contacts.InsertAsync(Arg.Any<Contact>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var contact = call.Arg<Contact>();
                store.Add(contact);
                return contact;
            });

        var first = await fixture.Matcher.MatchOrCreateAsync(new MatchChannelSenderContactInput
        {
            Email = "ada@example.com"
        });
        var second = await fixture.Matcher.MatchOrCreateAsync(new MatchChannelSenderContactInput
        {
            Email = "ADA@example.com",
            DisplayName = "Ada"
        });

        first.ShouldNotBeNull();
        first.Created.ShouldBeTrue();
        first.DisplayName.ShouldBe("ada@example.com");
        second.ShouldNotBeNull();
        second.Created.ShouldBeFalse();
        second.Id.ShouldBe(first.Id);
        store.Count.ShouldBe(1);
        await fixture.Events.Received(1).PublishAsync(Arg.Any<ContactCreatedEto>(), Arg.Any<bool>(), Arg.Any<bool>());
    }

    [Fact]
    public async Task Unknown_telegram_user_creates_one_contact_and_the_placeholder_does_not()
    {
        var fixture = new Fixture(enabled: true);
        var store = new List<Contact>();
        fixture.Contacts.FindByTelegramUserIdAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => store.FirstOrDefault(contact => contact.TelegramUserId == call.Arg<string>()));
        fixture.Contacts.InsertAsync(Arg.Any<Contact>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var contact = call.Arg<Contact>();
                store.Add(contact);
                return contact;
            });

        var placeholder = await fixture.Matcher.MatchOrCreateAsync(new MatchChannelSenderContactInput
        {
            TelegramUserId = "telegram",
            DisplayName = "Bot"
        });
        var first = await fixture.Matcher.MatchOrCreateAsync(new MatchChannelSenderContactInput
        {
            TelegramUserId = "99",
            DisplayName = "Ada"
        });
        var second = await fixture.Matcher.MatchOrCreateAsync(new MatchChannelSenderContactInput
        {
            TelegramUserId = "99"
        });

        placeholder.ShouldBeNull();
        first.ShouldNotBeNull();
        first.Created.ShouldBeTrue();
        first.TelegramUserId.ShouldBe("99");
        first.DisplayName.ShouldBe("Ada");
        second.ShouldNotBeNull();
        second.Id.ShouldBe(first.Id);
        second.Created.ShouldBeFalse();
        store.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Contact_limit_keeps_an_existing_match_and_skips_a_new_one()
    {
        var fixture = new Fixture(enabled: true);
        fixture.Features.GetOrNullAsync(SufiCrmFeatures.MaxContacts).Returns("1");
        fixture.Contacts.GetCountAsync(Arg.Any<CancellationToken>()).Returns(1L);
        var existing = new Contact(Guid.NewGuid(), fixture.TenantId, "Ada", email: "ada@example.com");
        fixture.Contacts.FindByEmailAsync("ada@example.com", Arg.Any<CancellationToken>()).Returns(existing);

        var matched = await fixture.Matcher.MatchOrCreateAsync(new MatchChannelSenderContactInput
        {
            Email = "ada@example.com"
        });
        var created = await fixture.Matcher.MatchOrCreateAsync(new MatchChannelSenderContactInput
        {
            Email = "new@example.com"
        });

        matched.ShouldNotBeNull();
        matched.Id.ShouldBe(existing.Id);
        created.ShouldBeNull();
        await fixture.Contacts.DidNotReceiveWithAnyArgs().InsertAsync(default!, default, default);
    }

    [Fact]
    public async Task Insert_conflict_returns_the_contact_that_won_the_race()
    {
        var fixture = new Fixture(enabled: true);
        var winner = new Contact(Guid.NewGuid(), fixture.TenantId, "Ada", email: "ada@example.com");
        winner.SetTelegramUserId("99");
        fixture.Contacts.FindByTelegramUserIdAsync("99", Arg.Any<CancellationToken>())
            .Returns(null, winner);
        fixture.Contacts.InsertAsync(Arg.Any<Contact>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns<Contact>(_ => throw new InvalidOperationException("duplicate"));

        var result = await fixture.Matcher.MatchOrCreateAsync(new MatchChannelSenderContactInput
        {
            TelegramUserId = "99",
            DisplayName = "Ada"
        });

        result.ShouldNotBeNull();
        result.Id.ShouldBe(winner.Id);
        result.Created.ShouldBeFalse();
        await fixture.Events.DidNotReceiveWithAnyArgs().PublishAsync(default(ContactCreatedEto)!, default, default);
    }

    [Fact]
    public void Channel_sender_match_is_off_unless_a_plan_turns_it_on()
    {
        SufiCrmFeatures.ChannelSenderMatch.ShouldBe("SufiCRM.ChannelSenderMatch");
    }

    private sealed class Fixture
    {
        public Fixture(bool enabled)
        {
            TenantId = Guid.NewGuid();
            Contacts = Substitute.For<IContactRepository>();
            Features = Substitute.For<IFeatureChecker>();
            Features.IsEnabledAsync(SufiCrmFeatures.ChannelSenderMatch).Returns(enabled);
            Contacts.UpdateAsync(Arg.Any<Contact>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<Contact>());
            var guids = Substitute.For<IGuidGenerator>();
            guids.Create().Returns(_ => Guid.NewGuid());
            Events = Substitute.For<IDistributedEventBus>();
            Events.PublishAsync(Arg.Any<ContactCreatedEto>(), Arg.Any<bool>(), Arg.Any<bool>())
                .Returns(Task.CompletedTask);
            var tenant = Substitute.For<ICurrentTenant>();
            tenant.Id.Returns(TenantId);
            var clock = Substitute.For<IClock>();
            clock.Now.Returns(DateTime.UtcNow);
            Matcher = new ChannelSenderContactMatcher(Contacts, Features, guids, Events, tenant, clock);
        }

        public Guid TenantId { get; }

        public IContactRepository Contacts { get; }

        public IFeatureChecker Features { get; }

        public IDistributedEventBus Events { get; }

        public ChannelSenderContactMatcher Matcher { get; }
    }
}
