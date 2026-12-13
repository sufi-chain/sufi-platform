using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;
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

public class TicketStatusHistoryPanelTests : BunitContext
{
    public TicketStatusHistoryPanelTests()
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
    public void TicketDetail_shows_who_moved_the_status_and_the_next_page()
    {
        var ticketId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var tickets = Substitute.For<ITicketAppService>();
        tickets.GetAsync(ticketId).Returns(new TicketDto
        {
            Id = ticketId,
            Number = "HD-30",
            Subject = "Status trail"
        });
        tickets.GetAvailableTransitionsAsync(ticketId).Returns([]);
        Services.AddSingleton(tickets);
        var comments = Substitute.For<ITicketCommentAppService>();
        comments.GetListAsync(ticketId).Returns([]);
        Services.AddSingleton(comments);
        var timeline = Substitute.For<ITicketTimelineAppService>();
        timeline.GetListAsync(ticketId).Returns([]);
        Services.AddSingleton(timeline);
        var history = Substitute.For<ITicketStatusHistoryAppService>();
        history.GetListAsync(
                Arg.Is<GetTicketStatusHistoryInput>(input => input.TicketId == ticketId && input.SkipCount == 0),
                Arg.Any<CancellationToken>())
            .Returns(new PagedResultDto<TicketStatusHistoryItemDto>(2, new List<TicketStatusHistoryItemDto>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    TicketId = ticketId,
                    FromStatusId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
                    FromStatusName = "In progress",
                    ToStatusName = "Resolved",
                    At = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc),
                    ByUserName = "Ada Lovelace"
                }
            }));
        Services.AddSingleton(history);
        Services.AddSingleton(new ChatMessageTimelineJsInterop(
            JSInterop.JSRuntime,
            NullLogger<ChatMessageTimelineJsInterop>.Instance));
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<TicketDetail>(parameters => parameters.Add(component => component.TicketId, ticketId));

        cut.WaitForAssertion(() =>
            Assert.Contains("Ticketing:More", cut.Markup, StringComparison.Ordinal));
        cut.FindAll("button").First(button => button.TextContent.Contains("Ticketing:More", StringComparison.Ordinal)).Click();
        cut.FindAll("[role='menuitem']").First(item => item.TextContent.Contains("Ticketing:More", StringComparison.Ordinal)).Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Ticketing:StatusHistory", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("In progress", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Resolved", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Ada Lovelace", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Ticketing:StatusHistoryLoadMore", cut.Markup, StringComparison.Ordinal);
        });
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
            Task.FromResult(AuthorizationResult.Failed());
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
