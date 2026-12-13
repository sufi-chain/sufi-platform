using System.Linq.Expressions;
using Microsoft.AspNetCore.Identity;
using IdentityUser = SufiChain.SufiPlatform.Identity.IdentityUser;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Engines;
using SufiChain.SufiPlatform.SufiHelpDesk.Ticketing.Engines;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Notifications;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Services;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Tickets;

public class TicketNotificationSendTests
{
    [Fact]
    public async Task A_mention_publishes_an_in_app_notification_and_an_email_when_preferences_allow_email()
    {
        var mentioned = new IdentityUser(Guid.NewGuid(), "ada", "ada@example.com");
        var authorId = Guid.NewGuid();
        var ticket = NewTicket();
        var dispatcher = new RecordingDispatcher();
        var notifier = new TicketMentionNotifier(
            Users(mentioned),
            Normalizer(),
            Substitute.For<Volo.Abp.Domain.Repositories.IRepository<TicketWatcher, Guid>>(),
            dispatcher,
            Substitute.For<IGuidGenerator>(),
            Substitute.For<ICurrentTenant>(),
            CurrentUser(authorId));

        await notifier.NotifyAsync(ticket, "Please look @ada, not a@b.co and not @ada again.");

        dispatcher.Contexts.Count.ShouldBe(1);
        var mention = dispatcher.Contexts[0];
        mention.EventName.ShouldBe(TicketingNotificationEventCatalog.Mentioned);
        mention.LimitToExtraRecipients.ShouldBeTrue();
        mention.ExtraRecipientUserIds.ShouldBe([mentioned.Id]);
        mention.ActorUserId.ShouldBe(authorId);

        var envelope = await PublishAsync(mention, NotificationChannels.InApp | NotificationChannels.Email, mentioned);
        envelope.Channels.HasFlag(NotificationChannels.InApp).ShouldBeTrue();
        envelope.Channels.HasFlag(NotificationChannels.Email).ShouldBeTrue();
        envelope.Recipients.ShouldContain(recipient => recipient.UserId == mentioned.Id && recipient.Email == mentioned.Email);

        var bus = await PublishToPlatformAsync(envelope);
        bus.OfType<InboxNotificationEto>().ShouldContain(eto => eto.UserIds.Contains(mentioned.Id));
        bus.OfType<SendEmailNotificationEto>().ShouldContain(eto => eto.To.Contains(mentioned.Email));
    }

    [Fact]
    public async Task A_mention_stays_in_app_only_when_email_is_turned_off_for_the_event()
    {
        var mentioned = new IdentityUser(Guid.NewGuid(), "ada", "ada@example.com");
        var mention = new TicketNotificationContext
        {
            TicketId = Guid.NewGuid(),
            TicketNumber = "T-C2",
            EventName = TicketingNotificationEventCatalog.Mentioned,
            ActorUserId = Guid.NewGuid(),
            ExtraRecipientUserIds = [mentioned.Id],
            LimitToExtraRecipients = true,
            Message = "@ada"
        };

        var envelope = await PublishAsync(mention, NotificationChannels.InApp, mentioned);

        envelope.Channels.ShouldBe(NotificationChannels.InApp);
        envelope.Recipients.Single().UserId.ShouldBe(mentioned.Id);
        envelope.Recipients.Single().Email.ShouldBeNull();

        var bus = await PublishToPlatformAsync(envelope);
        bus.OfType<InboxNotificationEto>().ShouldContain(eto => eto.UserIds.Contains(mentioned.Id));
        bus.OfType<SendEmailNotificationEto>().ShouldBeEmpty();
    }

    [Fact]
    public async Task Watchers_are_notified_on_status_change_comment_and_assignment()
    {
        var ticketId = Guid.NewGuid();
        var watcherId = Guid.NewGuid();
        var requesterId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var watcher = new IdentityUser(watcherId, "sam", "sam@example.com");
        var watchers = Substitute.For<Volo.Abp.Domain.Repositories.IRepository<TicketWatcher, Guid>>();
        watchers.GetListAsync(
                Arg.Any<Expression<Func<TicketWatcher, bool>>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns([new TicketWatcher(Guid.NewGuid(), null, ticketId, watcherId)]);
        var dispatcher = new RecordingDispatcher();
        var orchestrator = new DefaultTicketAutomationOrchestrator(
            Substitute.For<ITicketRepository>(),
            new TicketManager(Substitute.For<ITicketNumberGenerator>()),
            Substitute.For<IPriorityEngine>(),
            Substitute.For<ITicketRoutingService>(),
            Substitute.For<IAssignmentService>(),
            Substitute.For<ISlaComputationService>(),
            Substitute.For<IEscalationEngine>(),
            dispatcher,
            Substitute.For<IUnitOfWorkManager>(),
            Substitute.For<IDistributedEventBus>(),
            watchers);

        var context = new TicketAutomationContext
        {
            TicketId = ticketId,
            TicketNumber = "T-C2",
            RequesterUserId = requesterId,
            AssignedAgentId = assigneeId
        };

        await orchestrator.OnTransitionAsync(context, new TicketWorkflowTransitionInfo());
        await orchestrator.OnCommentAddedAsync(context, Guid.NewGuid(), isInternalNote: false);
        await orchestrator.OnAssignmentChangedAsync(context, previousAgentId: null);

        dispatcher.Contexts.Select(item => item.EventName).ShouldBe([
            nameof(TicketEventType.StatusChanged),
            nameof(TicketEventType.Replied),
            nameof(TicketEventType.Assigned)
        ]);

        foreach (var notification in dispatcher.Contexts)
        {
            notification.LimitToExtraRecipients.ShouldBeFalse();
            notification.ExtraRecipientUserIds.ShouldBe([watcherId]);
            notification.RequesterUserId.ShouldBe(requesterId);

            var envelope = await PublishAsync(
                notification,
                NotificationChannels.InApp | NotificationChannels.Email,
                watcher);
            envelope.Channels.HasFlag(NotificationChannels.InApp).ShouldBeTrue();
            envelope.Channels.HasFlag(NotificationChannels.Email).ShouldBeTrue();
            envelope.Recipients.ShouldContain(recipient => recipient.UserId == watcherId && recipient.Email == watcher.Email);
            envelope.Recipients.ShouldContain(recipient => recipient.UserId == requesterId);

            var bus = await PublishToPlatformAsync(envelope);
            bus.OfType<InboxNotificationEto>().Single().UserIds.ShouldContain(watcherId);
            bus.OfType<SendEmailNotificationEto>().Single().To.ShouldContain(watcher.Email);
        }
    }

    private static async Task<NotificationEnvelope> PublishAsync(
        TicketNotificationContext context,
        NotificationChannels channels,
        IdentityUser addressedUser)
    {
        var publisher = Substitute.For<INotificationPublisher>();
        NotificationEnvelope? sent = null;
        publisher.PublishAsync(Arg.Do<NotificationEnvelope>(envelope => sent = envelope), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var preferences = Substitute.For<INotificationPreferenceProvider>();
        preferences.GetChannelsAsync(context.EventName, Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(channels);
        var users = Substitute.For<IIdentityUserRepository>();
        users.GetListByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns([addressedUser]);
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Change(Arg.Any<Guid?>(), Arg.Any<string?>()).Returns(Substitute.For<IDisposable>());
        var dispatcher = new DefaultNotificationDispatcher(
            new ServiceMap(publisher, users),
            preferences,
            tenant,
            Substitute.For<IStringLocalizerFactory>(),
            Substitute.For<ILogger<DefaultNotificationDispatcher>>());

        await dispatcher.DispatchAsync(context);

        sent.ShouldNotBeNull();
        return sent!;
    }

    private static async Task<List<object>> PublishToPlatformAsync(NotificationEnvelope envelope)
    {
        var bus = Substitute.For<IDistributedEventBus>();
        var events = new List<object>();
        bus.PublishAsync(Arg.Any<InboxNotificationEto>(), Arg.Any<bool>(), Arg.Any<bool>())
            .Returns(call =>
            {
                events.Add(call.Arg<InboxNotificationEto>());
                return Task.CompletedTask;
            });
        bus.PublishAsync(Arg.Any<SendEmailNotificationEto>(), Arg.Any<bool>(), Arg.Any<bool>())
            .Returns(call =>
            {
                events.Add(call.Arg<SendEmailNotificationEto>());
                return Task.CompletedTask;
            });
        var publisher = new DistributedEventNotificationPublisher(bus, Substitute.For<ICurrentTenant>());
        await publisher.PublishAsync(envelope);
        return events;
    }

    private static IIdentityUserRepository Users(IdentityUser user)
    {
        var users = Substitute.For<IIdentityUserRepository>();
        users.FindByNormalizedUserNameAsync(user.NormalizedUserName, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(user);
        return users;
    }

    private static ILookupNormalizer Normalizer()
    {
        var normalizer = Substitute.For<ILookupNormalizer>();
        normalizer.NormalizeName(Arg.Any<string>()).Returns(call => call.Arg<string>().ToUpperInvariant());
        return normalizer;
    }

    private static ICurrentUser CurrentUser(Guid id)
    {
        var current = Substitute.For<ICurrentUser>();
        current.Id.Returns(id);
        return current;
    }

    private static Ticket NewTicket() => new(
        Guid.NewGuid(),
        "T-C2",
        "Mention",
        "Body",
        TicketPriority.Normal,
        Guid.NewGuid(),
        "qa@offline.test",
        null,
        DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid));

    private sealed class RecordingDispatcher : INotificationDispatcher
    {
        public List<TicketNotificationContext> Contexts { get; } = [];

        public Task DispatchAsync(TicketNotificationContext context, CancellationToken cancellationToken = default)
        {
            Contexts.Add(context);
            return Task.CompletedTask;
        }
    }

    private sealed class ServiceMap : IServiceProvider
    {
        private readonly INotificationPublisher _publisher;
        private readonly IIdentityUserRepository _users;

        public ServiceMap(INotificationPublisher publisher, IIdentityUserRepository users)
        {
            _publisher = publisher;
            _users = users;
        }

        public object? GetService(Type serviceType)
        {
            if (serviceType == typeof(INotificationPublisher))
            {
                return _publisher;
            }

            if (serviceType == typeof(IIdentityUserRepository))
            {
                return _users;
            }

            return null;
        }
    }
}
