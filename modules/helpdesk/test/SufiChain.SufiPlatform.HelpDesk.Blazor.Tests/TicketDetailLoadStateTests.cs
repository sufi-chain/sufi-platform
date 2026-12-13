using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

/// <summary>HD-1. A direct ticket link shows loading, then not-found only for a missing ticket.</summary>
public class TicketDetailLoadStateTests : BunitContext
{
    private readonly Guid _ticketId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    public TicketDetailLoadStateTests()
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
    }

    [Fact]
    public void TicketDetail_WhileLoading_ShowsLoadingNotNotFound()
    {
        var tickets = Substitute.For<ITicketAppService>();
        tickets.GetAsync(_ticketId).Returns(new TaskCompletionSource<TicketDto>().Task);
        Services.AddSingleton(tickets);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<TicketDetail>(parameters => parameters.Add(component => component.TicketId, _ticketId));

        Assert.Contains("sb-loading-skeleton", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain(TicketingErrorCodes.TicketNotFound, cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TicketDetail_GetAsyncEntityNotFound_ShowsNotFound()
    {
        var tickets = Substitute.For<ITicketAppService>();
        tickets.GetAsync(_ticketId).Returns<TicketDto>(_ => throw new EntityNotFoundException(typeof(TicketDto), _ticketId));
        Services.AddSingleton(tickets);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<TicketDetail>(parameters => parameters.Add(component => component.TicketId, _ticketId));
        await cut.WaitForAssertionAsync(() =>
            Assert.Contains(TicketingErrorCodes.TicketNotFound, cut.Markup, StringComparison.Ordinal));

        Assert.DoesNotContain("Ticketing:TicketLoadFailed", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TicketDetail_GetAsyncOtherError_ShowsErrorWithRetry()
    {
        var tickets = Substitute.For<ITicketAppService>();
        tickets.GetAsync(_ticketId).Returns<TicketDto>(_ => throw new InvalidOperationException("upstream"));
        Services.AddSingleton(tickets);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<TicketDetail>(parameters => parameters.Add(component => component.TicketId, _ticketId));
        await cut.WaitForAssertionAsync(() =>
            Assert.Contains("Ticketing:TicketLoadFailed", cut.Markup, StringComparison.Ordinal));

        Assert.Contains("Ticketing:Retry", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain(TicketingErrorCodes.TicketNotFound, cut.Markup, StringComparison.Ordinal);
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
