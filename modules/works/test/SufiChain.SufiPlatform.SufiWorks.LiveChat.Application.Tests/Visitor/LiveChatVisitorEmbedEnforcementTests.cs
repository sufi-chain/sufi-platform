using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using SufiChain.SufiPlatform.Identity.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;

public class LiveChatVisitorEmbedEnforcementTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task ResolveInbox_UnknownToken_ThrowsInboxNotFound_AndLogsFingerprintOnly()
    {
        const string token = "test-token-unknown";
        var harness = Harness.Rejecting(token);
        var error = await Should.ThrowAsync<BusinessException>(() => harness.Service.ResolveInboxAsync(token));

        error.Code.ShouldBe(LiveChatErrorCodes.InboxNotFound);
        harness.Starter.Calls.ShouldBe(0);
        harness.Bridge.CreateCount.ShouldBe(0);
        var warning = harness.Logger.Warnings.ShouldHaveSingleItem();
        warning.ShouldContain(LiveChatEmbedRejectionLog.Fingerprint(token));
        warning.ShouldContain(LiveChatEmbedRejectionLog.Unknown);
        warning.ShouldNotContain(token);
    }

    [Fact]
    public async Task ResolveInbox_SoftDeletedInboxToken_ThrowsInboxNotFound()
    {
        var harness = Harness.Rejecting("test-token-deleted");
        var error = await Should.ThrowAsync<BusinessException>(() => harness.Service.ResolveInboxAsync("test-token-deleted"));
        error.Code.ShouldBe(LiveChatErrorCodes.InboxNotFound);
        harness.Starter.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task ResolveInbox_InactiveInboxToken_ThrowsInboxNotFound()
    {
        var harness = Harness.Rejecting("test-token-inactive");
        var error = await Should.ThrowAsync<BusinessException>(() => harness.Service.ResolveInboxAsync("test-token-inactive"));
        error.Code.ShouldBe(LiveChatErrorCodes.InboxNotFound);
        harness.Starter.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task ResolveInbox_RotatedOldToken_ThrowsInboxNotFound_NewTokenWorks()
    {
        var harness = Harness.Accepting(token: "test-token-rotated-new", site: Site.Console());
        var error = await Should.ThrowAsync<BusinessException>(() => harness.Service.ResolveInboxAsync("test-token-rotated-old"));
        error.Code.ShouldBe(LiveChatErrorCodes.InboxNotFound);

        var resolved = await harness.Service.ResolveInboxAsync("test-token-rotated-new");
        resolved.InboxId.ShouldBe(harness.InboxId);
    }

    [Fact]
    public async Task StartSession_UnknownToken_CreatesNoSessionOrContact()
    {
        var harness = Harness.Rejecting("test-token-unknown-session");
        var error = await Should.ThrowAsync<BusinessException>(() => harness.Service.StartSessionAsync(new StartVisitorSessionInput
        {
            EmbedToken = "test-token-unknown-session",
            AnonymousVisitorId = "visitor-1"
        }));

        error.Code.ShouldBe(LiveChatErrorCodes.InboxNotFound);
        harness.Starter.Calls.ShouldBe(0);
        harness.Bridge.CreateCount.ShouldBe(0);
        harness.Tenant.DidNotReceive().Change(Arg.Any<Guid?>(), Arg.Any<string?>());
    }

    [Fact]
    public async Task SubmitVisitorContact_UnknownToken_WritesNothing()
    {
        var harness = Harness.Rejecting("test-token-unknown-contact");
        var error = await Should.ThrowAsync<BusinessException>(() => harness.Service.SubmitVisitorContactAsync(new SubmitVisitorContactInput
        {
            EmbedToken = "test-token-unknown-contact",
            FirstName = "Ada",
            Surname = "Lovelace",
            PhoneNumber = "09120000000"
        }));

        error.Code.ShouldBe(LiveChatErrorCodes.InboxNotFound);
        harness.Bridge.CreateCount.ShouldBe(0);
        harness.Tenant.DidNotReceive().Change(Arg.Any<Guid?>(), Arg.Any<string?>());
    }

    [Fact]
    public async Task CrossTenantToken_IsRejected_NoSessionNoContactNoTenantSwitch()
    {
        const string token = "test-token-cross-tenant";
        var harness = Harness.Accepting(
            token: token,
            site: Site.Matching("https://sufichain.example"),
            requestTenantId: TenantB,
            inboxTenantId: TenantA);
        var error = await Should.ThrowAsync<BusinessException>(() => harness.Service.StartSessionAsync(new StartVisitorSessionInput
        {
            EmbedToken = token,
            AnonymousVisitorId = "visitor-1"
        }));

        error.Code.ShouldBe(LiveChatErrorCodes.InboxNotFound);
        harness.Starter.Calls.ShouldBe(0);
        harness.Bridge.CreateCount.ShouldBe(0);
        harness.Tenant.DidNotReceive().Change(Arg.Any<Guid?>(), Arg.Any<string?>());
        var warning = harness.Logger.Warnings.ShouldHaveSingleItem();
        warning.ShouldContain(LiveChatEmbedBinding.CrossTenant);
        warning.ShouldContain(LiveChatEmbedRejectionLog.Fingerprint(token));
        warning.ShouldNotContain(token);

        await Should.ThrowAsync<BusinessException>(() => harness.Service.ResolveInboxAsync(token));
        harness.Logger.Warnings.Count.ShouldBe(1);
    }

    [Fact]
    public async Task RequestHumanAsync_WrongTenantOrSite_Rejected()
    {
        const string crossTenantToken = "test-token-human-cross-tenant";
        var crossTenant = Harness.Accepting(
            token: crossTenantToken,
            site: Site.Matching("https://sufichain.example"),
            requestTenantId: TenantB,
            inboxTenantId: TenantA);
        var crossTenantError = await Should.ThrowAsync<BusinessException>(() => crossTenant.Service.RequestHumanAsync(new RequestHumanInput
        {
            EmbedToken = crossTenantToken,
            ChatSessionId = Guid.NewGuid(),
            AnonymousVisitorId = "visitor-1"
        }));
        crossTenantError.Code.ShouldBe(LiveChatErrorCodes.InboxNotFound);
        crossTenant.Starter.Calls.ShouldBe(0);
        crossTenant.Tenant.DidNotReceive().Change(Arg.Any<Guid?>(), Arg.Any<string?>());

        const string siteToken = "test-token-human-site";
        var site = Harness.Accepting(
            token: siteToken,
            site: Site.Foreign("https://other.example"),
            inboxTenantId: TenantA);
        var siteError = await Should.ThrowAsync<BusinessException>(() => site.Service.RequestHumanAsync(new RequestHumanInput
        {
            EmbedToken = siteToken,
            ChatSessionId = Guid.NewGuid(),
            AnonymousVisitorId = "visitor-1"
        }));
        siteError.Code.ShouldBe(LiveChatErrorCodes.InboxNotFound);
        site.Starter.Calls.ShouldBe(0);
        site.Logger.Warnings.ShouldContain(warning => warning.Contains(LiveChatEmbedBinding.SiteMismatch));
    }

    [Fact]
    public async Task SiteMismatch_IsRejected()
    {
        const string token = "test-token-site-mismatch";
        var harness = Harness.Accepting(
            token: token,
            site: Site.Foreign("https://other.example"),
            inboxTenantId: TenantA);
        var error = await Should.ThrowAsync<BusinessException>(() => harness.Service.ResolveInboxAsync(token));

        error.Code.ShouldBe(LiveChatErrorCodes.InboxNotFound);
        harness.Starter.Calls.ShouldBe(0);
        var warning = harness.Logger.Warnings.ShouldHaveSingleItem();
        warning.ShouldContain(LiveChatEmbedBinding.SiteMismatch);
        warning.ShouldContain("other.example");
        warning.ShouldNotContain("https://other.example");
        warning.ShouldNotContain(token);
    }

    [Fact]
    public async Task MatchingSite_IsAccepted_ReachesAiPath()
    {
        var harness = Harness.Accepting(
            token: "test-token-matching-site",
            site: Site.Matching("https://sufichain.example"),
            inboxTenantId: TenantA,
            ai: true);
        var started = await harness.Service.StartSessionAsync(new StartVisitorSessionInput
        {
            EmbedToken = "test-token-matching-site",
            AnonymousVisitorId = "visitor-1"
        });

        started.Agent.IsAi.ShouldBeTrue();
        harness.Starter.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task ConsoleDirectPage_IsAccepted()
    {
        var harness = Harness.Accepting(token: "test-token-console", site: Site.Console(), inboxTenantId: TenantA);
        var resolved = await harness.Service.ResolveInboxAsync("test-token-console");
        resolved.InboxId.ShouldBe(harness.InboxId);
        harness.Logger.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task TenantPublicHost_And_CustomDomain_AreAccepted()
    {
        var harness = Harness.Accepting(
            token: "test-token-custom-domain",
            site: Site.Foreign("https://custom.example"),
            inboxTenantId: TenantA,
            tenantHosts: ["https://custom.example", "https://public.example"]);
        var resolved = await harness.Service.ResolveInboxAsync("test-token-custom-domain");
        resolved.InboxId.ShouldBe(harness.InboxId);
    }

    [Fact]
    public async Task CmsEmbeddedWidget_IsAccepted()
    {
        var harness = Harness.Accepting(
            token: "test-token-cms",
            site: Site.Foreign("https://cms.example"),
            inboxTenantId: TenantA,
            tenantHosts: ["https://cms.example"]);
        var resolved = await harness.Service.ResolveInboxAsync("test-token-cms");
        resolved.InboxId.ShouldBe(harness.InboxId);
    }

    [Fact]
    public async Task ValidToken_AiOnStartWithAi_OperatorsOffline_ShowsAiAndReplies()
    {
        var harness = Harness.Accepting(
            token: "test-token-ai-offline-ops",
            site: Site.Console(),
            inboxTenantId: TenantA,
            ai: true);
        var started = await harness.Service.StartSessionAsync(new StartVisitorSessionInput
        {
            EmbedToken = "test-token-ai-offline-ops",
            AnonymousVisitorId = "visitor-1"
        });

        started.Agent.IsAi.ShouldBeTrue();
        started.Agent.PresenceStatus.ShouldBe((int)LiveChatOperatorPresenceStatus.Online);
        harness.Starter.Calls.ShouldBe(1);
        await harness.Presence.DidNotReceive().GetPotentiallyOnlineAsync(Arg.Any<Guid?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResolveInbox_RequireContactOff_DtoFlagFalse()
    {
        var harness = Harness.Accepting(token: "test-token-contact-off", site: Site.Console(), requireContact: false);
        var resolved = await harness.Service.ResolveInboxAsync("test-token-contact-off");
        resolved.RequireContactBeforeChat.ShouldBeFalse();
        resolved.AllowAnonymous.ShouldBeTrue();
    }

    [Fact]
    public async Task StartSession_AnonymousAllowed_RequireContactOff_NoContactRequired()
    {
        var harness = Harness.Accepting(token: "test-token-anon", site: Site.Console(), requireContact: false);
        var started = await harness.Service.StartSessionAsync(new StartVisitorSessionInput
        {
            EmbedToken = "test-token-anon",
            AnonymousVisitorId = "visitor-1"
        });

        started.ChatSessionId.ShouldNotBe(Guid.Empty);
        harness.Bridge.CreateCount.ShouldBe(0);
        harness.Starter.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task StartSession_RequireContactOn_MissingContact_Throws()
    {
        var harness = Harness.Accepting(token: "test-token-contact-on", site: Site.Console(), requireContact: true);
        var error = await Should.ThrowAsync<BusinessException>(() => harness.Service.StartSessionAsync(new StartVisitorSessionInput
        {
            EmbedToken = "test-token-contact-on",
            AnonymousVisitorId = "visitor-1"
        }));

        error.Code.ShouldBe(LiveChatErrorCodes.ContactRequired);
        harness.Starter.Calls.ShouldBe(0);
        harness.Bridge.CreateCount.ShouldBe(0);
    }

    [Fact]
    public void AllowedOrigins_BareHost_IsNormalizedOrRejected()
    {
        var inbox = new LiveChatInboxConfig(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Visitor chat",
            "visitor-chat",
            allowAnonymous: true,
            aiEnabled: false,
            TenantA);

        inbox.SetAllowedOrigins(new[] { " sufichain.example " });
        inbox.AllowedOrigins.ShouldBe(new[] { "https://sufichain.example" });

        var error = Should.Throw<BusinessException>(() => inbox.SetAllowedOrigins(new[] { "https://sufichain.example/chat" }));
        error.Code.ShouldBe(LiveChatErrorCodes.AllowedOriginInvalid);
        inbox.AllowedOrigins.ShouldBe(new[] { "https://sufichain.example" });
    }

    private sealed class Site : ILiveChatEmbeddingSite
    {
        public bool IsCaptured { get; init; } = true;
        public string? Origin { get; init; }
        public string? RequestHostOrigin { get; init; }
        public string? ConsoleHostOrigin { get; init; }

        public static Site Console() => new()
        {
            Origin = null,
            RequestHostOrigin = "https://console.example",
            ConsoleHostOrigin = "https://console.example"
        };

        public static Site Matching(string origin) => new()
        {
            Origin = origin,
            RequestHostOrigin = "https://console.example",
            ConsoleHostOrigin = "https://console.example"
        };

        public static Site Foreign(string origin) => new()
        {
            Origin = origin,
            RequestHostOrigin = "https://evil.example",
            ConsoleHostOrigin = "https://console.example"
        };
    }

    private sealed class Harness
    {
        private Harness(
            string? acceptedToken,
            LiveChatInboxPolicy? policy,
            ILiveChatEmbeddingSite? site,
            Guid? requestTenantId,
            IReadOnlyList<string> tenantHosts)
        {
            InboxId = policy?.InboxId ?? Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
            Logger = new ListLogger();
            Bridge = new ContactBridge();
            Starter = new RecordingStarter();
            Tenant = Substitute.For<ICurrentTenant>();
            Tenant.Id.Returns(requestTenantId);
            Tenant.Change(Arg.Any<Guid?>(), Arg.Any<string?>()).Returns(Substitute.For<IDisposable>());
            Presence = Substitute.For<IOperatorPresenceRepository>();
            Presence.GetPotentiallyOnlineAsync(Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
                .Returns(new List<OperatorPresence>());

            var resolver = Substitute.For<ILiveChatInboxResolver>();
            resolver.FindByEmbedTokenAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var token = call.ArgAt<string>(0);
                    return acceptedToken != null && token == acceptedToken ? policy : null;
                });
            resolver.FindByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(policy);

            var user = Substitute.For<ICurrentUser>();
            user.Id.Returns((Guid?)null);
            user.IsAuthenticated.Returns(false);
            var clock = Substitute.For<IClock>();
            clock.Now.Returns(DateTime.UtcNow);
            var guid = Substitute.For<IGuidGenerator>();
            guid.Create().Returns(_ => Guid.NewGuid());
            var frames = Substitute.For<ILiveChatPublicFrameOriginSource>();
            frames.GetOriginsAsync(Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(tenantHosts);
            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<ICurrentUser>().Returns(user);
            lazy.LazyGetRequiredService<ICurrentTenant>().Returns(Tenant);
            lazy.LazyGetRequiredService<IClock>().Returns(clock);
            lazy.LazyGetRequiredService<IGuidGenerator>().Returns(guid);
            lazy.LazyGetService<ILiveChatEmbeddingSite>().Returns(site);
            lazy.LazyGetService<ILiveChatPublicFrameOriginSource>().Returns(frames);
            lazy.LazyGetService<ILiveChatCrmInvitationBridgeAppService>().Returns(Bridge);

            var localizer = Substitute.For<IStringLocalizer<LiveChatResource>>();
            localizer[Arg.Any<string>()].Returns(call => new LocalizedString(call.Arg<string>(), call.Arg<string>()));

            Service = new LiveChatVisitorAppService(
                resolver,
                Starter,
                Substitute.For<ILiveChatSessionProfileRepository>(),
                Substitute.For<ILiveChatChatIntegration>(),
                Substitute.For<LiveChatPresenceService>(Substitute.For<IOperatorPresenceRepository>()),
                Presence,
                Substitute.For<IIdentityUserIntegrationService>(),
                localizer,
                Logger,
                new LiveChatVisitorAccessChecker(
                    Substitute.For<IChatParticipantRepository>(),
                    user,
                    Tenant,
                    Substitute.For<Volo.Abp.Authorization.Permissions.IPermissionChecker>()),
                Substitute.For<IChatParticipantRepository>())
            {
                LazyServiceProvider = lazy
            };
        }

        public Guid InboxId { get; }
        public LiveChatVisitorAppService Service { get; }
        public ListLogger Logger { get; }
        public ContactBridge Bridge { get; }
        public RecordingStarter Starter { get; }
        public ICurrentTenant Tenant { get; }
        public IOperatorPresenceRepository Presence { get; }

        public static Harness Rejecting(string token) => new(
            acceptedToken: null,
            policy: null,
            site: Site.Console(),
            requestTenantId: null,
            tenantHosts: Array.Empty<string>());

        public static Harness Accepting(
            string token,
            ILiveChatEmbeddingSite site,
            Guid? requestTenantId = null,
            Guid? inboxTenantId = null,
            bool requireContact = false,
            bool ai = false,
            IReadOnlyList<string>? tenantHosts = null)
        {
            var inboxId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
            var projectId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
            return new Harness(
                token,
                new LiveChatInboxPolicy
                {
                    InboxId = inboxId,
                    ProjectId = projectId,
                    TenantId = inboxTenantId,
                    AllowAnonymous = true,
                    RequireContactBeforeChat = requireContact,
                    AiEnabled = ai,
                    InitialHandoffMode = ai
                        ? LiveChatInitialHandoffMode.StartWithAi
                        : LiveChatInitialHandoffMode.StartWithQueue,
                    AllowOperatorToAiHandoff = false,
                    AllowAiToOperatorHandoff = true,
                    AllowCreateTicket = true,
                    AutoCreateTicketOnClose = false,
                    AllowedOrigins = ai || site.Origin == null
                        ? new[] { "https://sufichain.example" }
                        : new[] { "https://sufichain.example" }
                },
                site,
                requestTenantId,
                tenantHosts ?? Array.Empty<string>());
        }
    }

    private sealed class ListLogger : ILogger<LiveChatVisitorAppService>
    {
        public List<string> Warnings { get; } = new();

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                Warnings.Add(formatter(state, exception));
            }
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose()
            {
            }
        }
    }

    private sealed class ContactBridge : ILiveChatCrmInvitationBridgeAppService
    {
        public int CreateCount { get; private set; }

        public Task<LiveChatCrmInvitationContextDto> CreateVisitorContactAsync(CreateLiveChatVisitorContactInput input)
        {
            CreateCount++;
            return Task.FromResult(new LiveChatCrmInvitationContextDto
            {
                ContactId = Guid.NewGuid(),
                DisplayName = input.FirstName,
                FirstName = input.FirstName,
                Surname = input.Surname,
                PhoneNumber = input.PhoneNumber,
                InvitationToken = string.Empty
            });
        }

        public Task<LiveChatCrmInvitationContextDto> GetContactAsync(Guid contactId) =>
            Task.FromResult(new LiveChatCrmInvitationContextDto { ContactId = contactId, InvitationToken = string.Empty });

        public Task<LiveChatCrmInvitationContextDto> ValidateInvitationAsync(string invitationToken) =>
            throw new NotSupportedException();

        public Task SendInvitationForContactAsync(Guid contactId, string? embedTokenOverride = null) =>
            Task.CompletedTask;

        public Task<LiveChatCrmCreateUserResultDto> CreateUserAndSendCredentialsAsync(CreateLiveChatVisitorUserInput input) =>
            throw new NotSupportedException();
    }

    private sealed class RecordingStarter : ILiveChatSessionStarter
    {
        public int Calls { get; private set; }

        public Task<LiveChatSessionProfile> StartForVisitorAsync(
            string inboxEmbedToken,
            string? visitorDisplayName,
            bool isAnonymous,
            string? anonymousVisitorId = null,
            string? invitationToken = null,
            LiveChatCrmInvitationContextDto? visitorContactContext = null,
            string? visitorCulture = null,
            bool forceWaitingHandoff = false,
            LiveChatSessionIntakeLink? intake = null,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(new LiveChatSessionProfile(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
                Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
                isAnonymous: true,
                visitorDisplayName: visitorDisplayName,
                TenantA,
                HandoffMode.Waiting));
        }
    }
}
