using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp.Authorization;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

/// <summary>
/// HDK-30. A stored KB draft clears the draft spinner and shows the text.
/// </summary>
public class TicketKbDraftReadyUiTests : BunitContext
{
    public TicketKbDraftReadyUiTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        this.AddAuthorization();
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        var authorization = new GrantingAuthorizationService();
        Services.AddSingleton<IAuthorizationService>(authorization);
        Services.AddSingleton<IAbpAuthorizationService>(authorization);
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        var messages = Substitute.For<IUiMessageService>();
        messages.SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(Task.CompletedTask);
        Services.AddSingleton(messages);
        Services.AddTicketDetailCollaboration();
    }

    [Fact]
    public void TicketDraftKbUi_CompletesSpinnerWhenKbDraftReadyArrives()
    {
        var ticketId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
        var tickets = Substitute.For<ITicketAppService>();
        tickets.GetAsync(ticketId).Returns(new TicketDto
        {
            Id = ticketId,
            Number = "HD-30",
            Subject = "Reset link",
            WorkflowStatusName = "Resolved",
            StopsSla = true
        });
        Services.AddSingleton(tickets);
        var comments = Substitute.For<ITicketCommentAppService>();
        comments.GetListAsync(ticketId).Returns([]);
        Services.AddSingleton(comments);
        var timeline = Substitute.For<ITicketTimelineAppService>();
        var draftEvent = new TicketEventDto
        {
            Id = Guid.NewGuid(),
            TicketId = ticketId,
            EventType = TicketEventType.KbDraftCreated,
            OccurredAt = DateTime.UtcNow
        };
        draftEvent.ExtraProperties[TicketEventExtraPropertyKeys.DraftText] = "## From the event";
        timeline.GetListAsync(ticketId).ReturnsForAnyArgs([draftEvent]);
        Services.AddSingleton(timeline);
        Services.AddSingleton(new ChatMessageTimelineJsInterop(
            JSInterop.JSRuntime,
            NullLogger<ChatMessageTimelineJsInterop>.Instance));

        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var cut = Render<TicketDetail>(parameters => parameters.Add(component => component.TicketId, ticketId));

        cut.WaitForAssertion(() =>
            Assert.Contains("## From the event", cut.Markup, StringComparison.Ordinal));

        var states = LoadingStates(cut.Instance);
        states["kb-draft"] = true;
        var apply = typeof(TicketDetail).GetMethod("ApplyKbDraftReady", BindingFlags.Instance | BindingFlags.NonPublic);
        apply!.Invoke(cut.Instance, ["## From the event"]);
        cut.Render();

        Assert.False(states.ContainsKey("kb-draft"));
        Assert.Contains("## From the event", cut.Markup, StringComparison.Ordinal);
    }

    private static System.Collections.Concurrent.ConcurrentDictionary<string, bool> LoadingStates(object instance)
    {
        var type = instance.GetType();
        while (type != null)
        {
            var property = type.GetProperty("LoadingStates", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
            if (property != null)
            {
                return (System.Collections.Concurrent.ConcurrentDictionary<string, bool>)property.GetValue(instance)!;
            }

            type = type.BaseType;
        }

        throw new InvalidOperationException("LoadingStates was not found.");
    }

    private sealed class HostTenant : ICurrentTenant
    {
        public bool IsAvailable => false;
        public Guid? Id => null;
        public string? Name => null;
        public IDisposable Change(Guid? id, string? name = null) => new Noop();
        private sealed class Noop : IDisposable { public void Dispose() { } }
    }

    private sealed class PageLayoutStub : IPageLayout
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        public string? Title { get; set; }
        public string? Subtitle { get; set; }
        public ObservableCollection<BreadcrumbItem> BreadcrumbItems { get; } = new();
        public ObservableCollection<PageToolbarItem> ToolbarItems { get; } = new();
        public object? ToolbarContent { get; set; }
        public void Reset() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
    }

    private sealed class GrantingAuthorizationService : IAbpAuthorizationService
    {
        public ClaimsPrincipal CurrentPrincipal { get; } = new(new ClaimsIdentity());
        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Failed());
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(policyName == TicketingPermissions.UseAiSuggestions
                ? AuthorizationResult.Success()
                : AuthorizationResult.Failed());
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => KeyLocalizer.Instance;
        public IStringLocalizer Create(string baseName, string location) => KeyLocalizer.Instance;
    }

    private sealed class KeyLocalizer : IStringLocalizer
    {
        public static readonly KeyLocalizer Instance = new();
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, name, resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, name, resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
