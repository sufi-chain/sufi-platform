using System.Collections.ObjectModel;
using System.Reflection;
using System.ComponentModel;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using NSubstitute;
using SufiChain.SufiBlazor.Components.Overlays;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Admin;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Alerts;
using SufiChain.SufiPlatform.UI.BlockUi;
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

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

public class SettingsDialogDirtyCloseTests : BunitContext
{
    private readonly IUiMessageService _messages = Substitute.For<IUiMessageService>();
    private readonly IPriorityRuleAppService _rules = Substitute.For<IPriorityRuleAppService>();

    public SettingsDialogDirtyCloseTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        Services.AddSingleton<ICurrentUserAccessor>(Substitute.For<ICurrentUserAccessor>());
        Services.AddSingleton(_messages);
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
        Services.AddSingleton(_rules);
        _rules.GetListAsync(Arg.Any<GetPriorityRulesInput>())
            .Returns(new PagedResultDto<PriorityRuleDto>(0, []));
        this.AddAuthorization().SetAuthorized("admin");
        Services.AddSingleton<IAuthorizationService>(new GrantingAuthorizationService(TicketingPermissions.ManageRouting));
    }

    [Fact]
    public async Task Clean_form_closes_without_a_confirm()
    {
        var close = new SettingsDialogClose();
        close.Capture("subject|0");

        var allowed = await close.AllowAsync(close.IsDirty("subject|0"), () => Task.FromResult(false));

        Assert.True(allowed);
    }

    [Fact]
    public async Task Dirty_form_uses_the_confirm_result()
    {
        var close = new SettingsDialogClose();
        close.Capture("subject|0");
        var calls = 0;

        var declined = await close.AllowAsync(close.IsDirty("edited|0"), () =>
        {
            calls++;
            return Task.FromResult(false);
        });
        var accepted = await close.AllowAsync(close.IsDirty("edited|0"), () =>
        {
            calls++;
            return Task.FromResult(true);
        });

        Assert.False(declined);
        Assert.True(accepted);
        Assert.Equal(2, calls);
    }

    [Fact]
    public void Clean_priority_dialog_closes_from_the_header_without_confirm()
    {
        var cut = Render<PriorityRules>();
        OpenCreate(cut);

        cut.Find(".sb-dialog__close-btn").Click();

        cut.WaitForAssertion(() => Assert.False(cut.FindComponent<SbDialog>().Instance.Open));
        _messages.DidNotReceive().ConfirmAsync(
            Arg.Any<string>(),
            Arg.Any<string?>(),
            Arg.Any<Action<UiMessageOptions>?>());
    }

    [Fact]
    public void Dirty_priority_dialog_stays_open_when_close_or_escape_is_declined()
    {
        _messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(false);
        var cut = Render<PriorityRules>();
        OpenAndType(cut);

        cut.Find(".sb-dialog__close-btn").Click();

        cut.WaitForAssertion(() => Assert.True(cut.FindComponent<SbDialog>().Instance.Open));
        var edit = typeof(PriorityRules).GetField("_edit", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(cut.Instance);
        Assert.Equal("Edited subject", edit!.GetType().GetProperty("Name")!.GetValue(edit));
        _messages.Received().ConfirmAsync(
            Arg.Is<string>(message => message.Contains("Ticketing:DiscardUnsavedChanges", StringComparison.Ordinal)),
            Arg.Any<string?>(),
            Arg.Any<Action<UiMessageOptions>?>());

        cut.Find("dialog.sb-dialog").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.WaitForAssertion(() => Assert.True(cut.FindComponent<SbDialog>().Instance.Open));
        _messages.Received(2).ConfirmAsync(
            Arg.Is<string>(message => message.Contains("Ticketing:DiscardUnsavedChanges", StringComparison.Ordinal)),
            Arg.Any<string?>(),
            Arg.Any<Action<UiMessageOptions>?>());
    }

    [Fact]
    public void Dirty_priority_dialog_closes_after_the_discard_is_confirmed()
    {
        _messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(true);
        var cut = Render<PriorityRules>();
        OpenAndType(cut);
        cut.Find(".sb-dialog__body input[type=number]").Change("4");

        cut.FindAll("button").First(button => button.TextContent.Contains("Cancel", StringComparison.Ordinal)).Click();

        cut.WaitForAssertion(() => Assert.False(cut.FindComponent<SbDialog>().Instance.Open));
        _messages.Received().ConfirmAsync(
            Arg.Is<string>(message => message.Contains("Ticketing:DiscardUnsavedChanges", StringComparison.Ordinal)),
            Arg.Any<string?>(),
            Arg.Any<Action<UiMessageOptions>?>());
    }

    private static void OpenCreate(IRenderedComponent<PriorityRules> cut)
    {
        cut.WaitForAssertion(() => Assert.Contains("Ticketing:GlobalPriorityDescription", cut.Markup, StringComparison.Ordinal));
        var open = typeof(PriorityRules).GetMethod("OpenCreateAsync", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("OpenCreateAsync was not found.");
        var task = (Task)open.Invoke(cut.Instance, null)!;
        task.GetAwaiter().GetResult();
        cut.Render();
        cut.WaitForAssertion(() => Assert.True(cut.FindComponent<SbDialog>().Instance.Open));
    }

    private static void OpenAndType(IRenderedComponent<PriorityRules> cut)
    {
        OpenCreate(cut);
        cut.Find(".sb-dialog__body input.sb-text-field__input").Change("Edited subject");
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

    private sealed class GrantingAuthorizationService : IAbpAuthorizationService
    {
        private readonly HashSet<string> _granted;

        public GrantingAuthorizationService(params string[] granted) =>
            _granted = new HashSet<string>(granted, StringComparer.Ordinal);

        public ClaimsPrincipal CurrentPrincipal { get; } = new(new ClaimsIdentity());

        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Failed());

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
