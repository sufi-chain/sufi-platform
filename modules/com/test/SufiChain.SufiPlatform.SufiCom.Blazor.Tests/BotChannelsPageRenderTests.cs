using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor.Pages.Admin;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Permissions;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization;
using Volo.Abp.Features;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class BotChannelsPageRenderTests : BunitContext
{
    private readonly IBotChannelBindingAppService _bindings = Substitute.For<IBotChannelBindingAppService>();

    public BotChannelsPageRenderTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(true);
        Services.AddSingleton(features);
        var authorization = new GrantingAuthorizationService(ChatBotPermissions.Bindings.Manage);
        Services.AddSingleton<IAuthorizationService>(authorization);
        Services.AddSingleton<IAbpAuthorizationService>(authorization);
        Services.AddSingleton(_bindings);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    [Fact]
    public void ExistingBinding_RendersReadOnlyAddressesWithoutThrowing()
    {
        var botId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        _bindings.GetListByBotAsync(botId).Returns(new ListResultDto<BotChannelBindingDto>(
        [
            new BotChannelBindingDto
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                BotDefinitionId = botId,
                BindingKey = "qa-chat",
                ChannelType = BotChannelType.Telegram,
                IsEnabled = true,
                HasSecret = true
            }
        ]));

        var cut = Render<BotChannelsPage>(parameters => parameters.Add(page => page.BotId, botId));

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("/bot/qa-chat"));
        cut.Markup.ShouldContain("/help/qa-chat");
        cut.Markup.ShouldContain("qa-chat");
        cut.Markup.ShouldContain("Binding:ReregisterWebhook");
        cut.Markup.ShouldContain("Channel:Telegram");
    }

    [Fact]
    public async Task EmptySave_ShowsOneInlineRequiredErrorAndDoesNotCallTheApi()
    {
        var botId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        _bindings.GetListByBotAsync(botId).Returns(new ListResultDto<BotChannelBindingDto>([]));

        var cut = Render<BotChannelsPage>(parameters => parameters.Add(page => page.BotId, botId));
        cut.WaitForAssertion(() => cut.FindAll("button").Any(button => button.TextContent.Contains("Action:Save")).ShouldBeTrue());

        var save = cut.FindAll("button").Single(button => button.TextContent.Contains("Action:Save"));
        await cut.InvokeAsync(() => save.Click());
        await cut.InvokeAsync(() => save.Click());

        Occurrences(cut.Markup, "Validation:BindingKeyRequired").ShouldBe(1);
        cut.Markup.ShouldNotContain("The BindingKey field is required.");
        await _bindings.DidNotReceive().CreateAsync(Arg.Any<CreateBotChannelBindingInput>());
        await _bindings.DidNotReceive().UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateBotChannelBindingInput>());
    }

    [Fact]
    public void Reregister_ShowsTheMissingWebhookWarning()
    {
        var botId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var bindingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        _bindings.GetListByBotAsync(botId).Returns(new ListResultDto<BotChannelBindingDto>(
        [
            new BotChannelBindingDto
            {
                Id = bindingId,
                BotDefinitionId = botId,
                BindingKey = "qa-chat",
                ChannelType = BotChannelType.Telegram,
                IsEnabled = true
            }
        ]));
        _bindings.RegisterWebhookAsync(bindingId).Returns(new BotChannelBindingDto
        {
            Id = bindingId,
            WebhookUrlMissing = true
        });

        var cut = Render<BotChannelsPage>(parameters => parameters.Add(page => page.BotId, botId));
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Binding:ReregisterWebhook"));
        cut.FindAll("button").Single(button => button.TextContent.Contains("Binding:ReregisterWebhook")).Click();

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Binding:WebhookNotRegistered"));
        Occurrences(cut.Markup, "Binding:WebhookNotRegistered").ShouldBe(1);
    }

    private static int Occurrences(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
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
