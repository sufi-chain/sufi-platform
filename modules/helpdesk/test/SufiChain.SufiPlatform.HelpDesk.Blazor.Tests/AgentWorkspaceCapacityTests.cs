using System.Collections.ObjectModel;
using System.ComponentModel;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Agents;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.AgentWorkspace;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Users;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class AgentWorkspaceCapacityTests : BunitContext
{
    public AgentWorkspaceCapacityTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(false);
        Services.AddSingleton(features);
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        var messages = Substitute.For<IUiMessageService>();
        messages.SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(Task.CompletedTask);
        Services.AddSingleton(messages);
        var currentUser = Substitute.For<ICurrentUserAccessor>();
        currentUser.Id.Returns(Guid.NewGuid());
        currentUser.IsAuthenticated.Returns(true);
        currentUser.Roles.Returns([]);
        Services.AddSingleton(currentUser);
        var capacity = Substitute.For<IAgentCapacityAppService>();
        capacity.GetMineAsync().Returns(new AgentCapacityDto
        {
            UserId = Guid.NewGuid(),
            OpenTickets = 2,
            MaxOpenTickets = 10
        });
        Services.AddSingleton(capacity);
        var presence = Substitute.For<IAgentPresenceAppService>();
        presence.GetMyStatusAsync().Returns(new AgentPresenceDto
        {
            AgentUserId = Guid.NewGuid(),
            Status = AgentPresenceStatus.Online,
            EffectiveStatus = AgentPresenceStatus.Online
        });
        Services.AddSingleton(presence);
        var tickets = Substitute.For<ITicketAppService>();
        tickets.GetListAsync(Arg.Any<GetTicketsInput>())
            .Returns(new PagedResultDto<TicketListDto>(0, new List<TicketListDto>()));
        tickets.GetTeamQueueAsync(Arg.Any<GetTeamQueueInput>())
            .Returns(new PagedResultDto<TicketListDto>(0, new List<TicketListDto>()));
        Services.AddSingleton(tickets);
        this.AddAuthorization().SetAuthorized("agent");
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    [Fact]
    public void AgentWorkspace_ShowsOpenOverCapacity()
    {
        var cut = Render<AgentWorkspace>();

        cut.WaitForAssertion(() =>
            Assert.Contains("2 / 10", cut.Find(".hd-queue-pill").TextContent, StringComparison.Ordinal));
    }

    private sealed class HostTenant : ICurrentTenant
    {
        public bool IsAvailable => false;

        public Guid? Id => null;

        public string? Name => null;

        public IDisposable Change(Guid? id, string? name = null) => new Noop();

        private sealed class Noop : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }

    private sealed class PageLayoutStub : IPageLayout
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public string? Title { get; set; }

        public string? Subtitle { get; set; }

        public ObservableCollection<BreadcrumbItem> BreadcrumbItems { get; } = new();

        public ObservableCollection<PageToolbarItem> ToolbarItems { get; } = new();

        public object? ToolbarContent { get; set; }

        public void Reset()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
        }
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

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, name, resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, name, resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
