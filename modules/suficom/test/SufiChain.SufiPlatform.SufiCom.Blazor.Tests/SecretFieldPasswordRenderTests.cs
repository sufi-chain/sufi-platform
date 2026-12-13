using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Security.Claims;
using AngleSharp.Dom;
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

public class SecretFieldPasswordRenderTests : BunitContext
{
    public SecretFieldPasswordRenderTests()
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
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(true);
        Services.AddSingleton(features);
        var authorization = new GrantingAuthorizationService(
            SufiComPermissions.Admin.Channels.Default,
            SufiComPermissions.Admin.Channels.Create,
            SufiComPermissions.Admin.Channels.Edit,
            SufiComPermissions.Admin.Channels.Delete,
            SufiComPermissions.Admin.Configuration.Manage,
            SufiComPermissions.Admin.TelegramConnections.View,
            SufiComPermissions.Admin.TelegramConnections.Manage,
            SufiComPermissions.Admin.TelegramConnections.Connect);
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
    public void Channels_bot_token_renders_as_password()
    {
        var cut = Render<ChannelsPage>();

        cut.WaitForAssertion(() => PasswordInput(cut, "Channels:BotToken"));
    }

    [Fact]
    public void Email_ticket_and_telegram_secret_fields_use_the_password_type()
    {
        var root = FindWorkspaceRoot();
        AssertPasswordField(root, Path.Combine("modules", "suficom", "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "EmailChannelConfiguration.razor"), "EmailConnector:InboundPassword");
        AssertPasswordField(root, Path.Combine("modules", "suficom", "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "EmailChannelConfiguration.razor"), "EmailConnector:SmtpPassword");
        AssertPasswordField(root, Path.Combine("modules", "suficom", "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "TicketEmailConfiguration.razor"), "EmailConnector:InboundPassword");
        AssertPasswordField(root, Path.Combine("modules", "suficom", "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "TicketEmailConfiguration.razor"), "EmailConnector:SmtpPassword");
        AssertPasswordField(root, Path.Combine("modules", "suficom", "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "TelegramConnections.razor"), "TelegramConnections:Password");
        AssertPasswordField(root, Path.Combine("modules", "suficom", "chat-bot", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor", "Pages", "Admin", "BotChannelsPage.razor"), "Field:Secret");
        AssertPasswordField(root, Path.Combine("modules", "suficom", "chat-bot", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor", "Pages", "Admin", "BotChannelsPage.razor"), "Field:BotToken");
    }

    [Fact]
    public void No_razor_file_passes_InputType_to_SbTextField()
    {
        var root = FindWorkspaceRoot();
        var hits = new List<string>();
        foreach (var file in Directory.EnumerateFiles(root, "*.razor", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || file.Contains($"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            if (text.Contains("InputType=\"SbInputType", StringComparison.Ordinal)
                || text.Contains("InputType='SbInputType", StringComparison.Ordinal))
            {
                hits.Add(Path.GetRelativePath(root, file));
            }
        }

        hits.ShouldBeEmpty();
        File.ReadAllText(Path.Combine(
                root,
                "modules",
                "suficom",
                "chat-bot",
                "src",
                "SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor",
                "Pages",
                "Admin",
                "BotChannelsPage.razor"))
            .ShouldContain("Type=\"password\"");
    }

    private static void AssertPasswordField(string root, string relativePath, string label)
    {
        var text = File.ReadAllText(Path.Combine(root, relativePath));
        var labelAt = text.IndexOf(label, StringComparison.Ordinal);
        labelAt.ShouldBeGreaterThanOrEqualTo(0);
        var tagStart = text.LastIndexOf("<SbTextField", labelAt, StringComparison.Ordinal);
        var tagEnd = text.IndexOf("/>", labelAt, StringComparison.Ordinal);
        var tag = text.Substring(tagStart, tagEnd - tagStart);
        tag.ShouldContain("Type=\"password\"");
        tag.ShouldNotContain("InputType=");
    }

    private static void PasswordInput<TComponent>(IRenderedComponent<TComponent> cut, string label)
        where TComponent : Microsoft.AspNetCore.Components.IComponent
    {
        var field = cut.FindAll(".sb-text-field-wrapper")
            .Single(wrapper => wrapper.TextContent.Contains(label, StringComparison.Ordinal));
        field.QuerySelector("input")!.GetAttribute("type").ShouldBe("password");
        field.QuerySelector("input")!.GetAttribute("autocomplete").ShouldBe("new-password");
    }

    private static string FindWorkspaceRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "modules"))
                && Directory.Exists(Path.Combine(dir.FullName, "sufi-platform"))
                && Directory.Exists(Path.Combine(dir.FullName, "independent-projects")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Workspace root was not found from the test output directory.");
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
