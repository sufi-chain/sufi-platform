using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiBlazor.Localization;
using ChannelsPage = global::SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin.Channels;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp.Authorization;
using Volo.Abp.Features;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class ChannelsFeatureCheckTests : BunitContext
{
    private readonly IFeatureChecker _features = Substitute.For<IFeatureChecker>();
    private int _featureCalls;

    public ChannelsFeatureCheckTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        _features.IsEnabledAsync(Arg.Any<string>()).Returns(_ =>
        {
            _featureCalls++;
            if (_featureCalls == 1)
            {
                throw new NullReferenceException("feature cache");
            }

            return Task.FromResult(true);
        });
        Services.AddSingleton(_features);
        var authorization = new GrantingAuthorizationService(
            SufiComPermissions.Admin.Channels.Default,
            SufiComPermissions.Admin.Channels.Create,
            SufiComPermissions.Admin.Channels.Edit,
            SufiComPermissions.Admin.Channels.Delete);
        Services.AddSingleton<IAuthorizationService>(authorization);
        Services.AddSingleton<IAbpAuthorizationService>(authorization);
        var channels = Substitute.For<IChannelAppService>();
        channels.GetListAsync().Returns([]);
        channels.GetFormOptionsAsync().Returns(new ChannelFormOptionsDto());
        Services.AddSingleton(channels);
        var bots = Substitute.For<ITelegramBotConnectionAppService>();
        bots.GetListAsync().Returns([]);
        Services.AddSingleton(bots);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    [Fact]
    public void Feature_check_failure_shows_retry_and_a_second_call_loads()
    {
        var cut = Render<ChannelsPage>();

        cut.WaitForAssertion(() => cut.Find(".channels-load-failed"));
        cut.Markup.ShouldContain("Channels:LoadFailed");
        cut.Markup.ShouldNotContain("Channels:BotToken");

        var retry = cut.Find(".channels-load-failed button");
        retry.Click();

        cut.WaitForAssertion(() => cut.Markup.Contains("Channels:BotToken", StringComparison.Ordinal));
        cut.Markup.ShouldNotContain("Channels:LoadFailed");
        _featureCalls.ShouldBeGreaterThan(1);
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
        private readonly HashSet<string> _granted;

        public GrantingAuthorizationService(params string[] granted) =>
            _granted = new HashSet<string>(granted, StringComparer.Ordinal);

        public ClaimsPrincipal CurrentPrincipal { get; } = new(new ClaimsIdentity("test"));

        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Success());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(_granted.Contains(policyName) ? AuthorizationResult.Success() : AuthorizationResult.Failed());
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
            new(name, string.Format(System.Globalization.CultureInfo.InvariantCulture, name, arguments), resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(System.Globalization.CultureInfo.InvariantCulture, name, arguments), resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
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
}
