using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.Users;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.UI.Alerts;
using SufiChain.SufiPlatform.UI.BlockUi;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.ExceptionHandling;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.Notifications;
using SufiChain.SufiPlatform.UI.PageToolbars;
using SufiChain.SufiPlatform.UI.Progression;
using SufiChain.SufiPlatform.UI.Users;
using Volo.Abp.Authorization;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

/// <summary>CMS-36. Pages.Create shows New even when Site Settings is refused.</summary>
public class CmsContentListCreateGrantTests : BunitContext
{
    public CmsContentListCreateGrantTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
    }

    [Fact]
    public async Task CmsContentList_CreateGrantedWithoutSiteSettings_ShowsNewButton()
    {
        var pages = Pages();
        var site = SiteThatThrows();
        Register(pages, site, grantCreate: true);

        var cut = Render<CmsContentList>(parameters => parameters.Add(component => component.Kind, PageKind.Page));

        Assert.Contains("CmsList:New:Page", ToolbarText(cut), StringComparison.Ordinal);
        await site.DidNotReceive().GetAsync();
    }

    [Fact]
    public async Task CmsContentList_CreateDialog_WorksWithoutSiteSettings()
    {
        var pages = Pages();
        var site = SiteThatThrows();
        Register(pages, site, grantCreate: true);

        var cut = Render<CmsContentList>(parameters => parameters.Add(component => component.Kind, PageKind.Page));
        var open = cut.Instance.GetType().GetMethod("OpenCreateAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        await cut.InvokeAsync(() => (Task)open!.Invoke(cut.Instance, null)!);

        Assert.Contains("CmsList:New:Page", ToolbarText(cut), StringComparison.Ordinal);
        await site.DidNotReceive().GetAsync();
        await pages.Received(1).GetListDefaultsAsync();
    }

    private void Register(IPageAppService pages, ISiteSettingsAppService site, bool grantCreate)
    {
        Services.AddSingleton(Substitute.For<ICurrentTenant>());
        Services.AddSingleton(Substitute.For<ICurrentUserAccessor>());
        var messages = Substitute.For<IUiMessageService>();
        messages.ErrorAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>()).Returns(Task.CompletedTask);
        Services.AddSingleton(messages);
        Services.AddSingleton(Substitute.For<IUiNotificationService>());
        Services.AddSingleton(Substitute.For<IAlertManager>());
        Services.AddSingleton(Substitute.For<IBlockUiService>());
        Services.AddSingleton(Substitute.For<IUiPageProgressService>());
        Services.AddSingleton(Substitute.For<IUserExceptionInformer>());
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        Services.AddSingleton(pages);
        Services.AddSingleton(site);
        Services.AddSingleton(new CmsHooshvareConversationFactory(
            Substitute.For<IHooshvareRuntimeAppService>(),
            Substitute.For<ISufiCMSHooshvareResolver>(),
            Substitute.For<IHooshvareCatalogAppService>(),
            Substitute.For<IChatComposerCapabilitiesAppService>(),
            Substitute.For<IChatSessionAppService>(),
            Substitute.For<IChatMessageAppService>(),
            Substitute.For<ICmsPendingActionAppService>(),
            Substitute.For<IChatHubClientService>(),
            Substitute.For<ICurrentUser>(),
            NullLogger<CmsHooshvareConversation>.Instance));
        this.AddAuthorization();
        var granting = new GrantingAuthorizationService(grantCreate);
        Services.AddSingleton<IAuthorizationService>(granting);
        Services.AddSingleton<IAbpAuthorizationService>(granting);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    private static IPageAppService Pages()
    {
        var pages = Substitute.For<IPageAppService>();
        pages.GetListAsync(Arg.Any<GetPagesInput>()).Returns(new PagedResultDto<PageListItemDto>(0, []));
        pages.GetListDefaultsAsync().Returns(new CmsPageListDefaultsDto
        {
            DefaultCulture = "fa",
            OnboardingCompleted = true,
            EnabledCultures = [new CmsCultureDto { Name = "fa", DisplayName = "فارسی" }]
        });
        pages.GetSectionTemplatesAsync().Returns([]);
        return pages;
    }

    private static ISiteSettingsAppService SiteThatThrows()
    {
        var site = Substitute.For<ISiteSettingsAppService>();
        site.GetAsync().Returns<SiteSettingsDto>(_ => throw new UnauthorizedAccessException("site settings"));
        return site;
    }

    private static string ToolbarText(IRenderedComponent<CmsContentList> cut)
    {
        var layout = cut.Services.GetRequiredService<IPageLayout>();
        if (layout.ToolbarContent is not RenderFragment fragment)
        {
            return cut.Markup;
        }

        using var host = new BunitContext();
        host.JSInterop.Mode = JSRuntimeMode.Loose;
        host.Services.AddLogging();
        host.Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        host.Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        var rendered = host.Render(fragment);
        return rendered.Markup;
    }

    private sealed class PageLayoutStub : IPageLayout
    {
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        public string? Title { get; set; }
        public string? Subtitle { get; set; }
        public System.Collections.ObjectModel.ObservableCollection<BreadcrumbItem> BreadcrumbItems { get; } = new();
        public System.Collections.ObjectModel.ObservableCollection<PageToolbarItem> ToolbarItems { get; } = new();
        public object? ToolbarContent { get; set; }
        public void Reset() => PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Title)));
    }

    private sealed class GrantingAuthorizationService : IAbpAuthorizationService
    {
        private readonly bool _create;

        public GrantingAuthorizationService(bool create) => _create = create;

        public ClaimsPrincipal CurrentPrincipal { get; } = new(new ClaimsIdentity("test"));
        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Failed());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(policyName == CMSPermissions.Pages.Create && _create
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
