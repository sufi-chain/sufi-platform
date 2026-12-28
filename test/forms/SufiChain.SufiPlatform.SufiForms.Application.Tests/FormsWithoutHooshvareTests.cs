using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiForms.Blazor.Components;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Hooshvare;
using SufiChain.SufiPlatform.UI.Messages;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class FormsWithoutHooshvareTests : BunitContext
{
    private readonly IUiMessageService _messages = Substitute.For<IUiMessageService>();

    public FormsWithoutHooshvareTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton(_messages);
        Services.AddSingleton(Substitute.For<IFormCreatorAppService>());
        Services.AddSingleton(Substitute.For<IFormRecordHooshvareAppService>());
        Services.AddSingleton(Substitute.For<IChatComposerCapabilitiesAppService>());
        Services.AddSingleton(Substitute.For<SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services.IChatHubClientService>());
        ComponentFactories.AddStub<FormManualCreateWizard>();
    }

    [Fact]
    public async Task Creator_is_constructed_and_reports_hooshvare_unavailable()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IFormDefinitionAppService>());
        services.AddTransient<FormCreatorAppService>();
        await using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<FormCreatorAppService>().ShouldNotBeNull();

        var creator = new AuthorizedCreator(Substitute.For<IFormDefinitionAppService>(), provider);
        (await Should.ThrowAsync<BusinessException>(() => creator.ConverseAsync(new FormCreatorConversationInput())))
            .Code.ShouldBe(SufiFormsErrorCodes.HooshvareUnavailable);
        (await Should.ThrowAsync<BusinessException>(() => creator.BuildAsync(new FormCreatorBuildInput { Confirmed = true, Proposal = "Approved requirements" })))
            .Code.ShouldBe(SufiFormsErrorCodes.HooshvareUnavailable);
        (await Should.ThrowAsync<BusinessException>(() => creator.CreateComposerSessionAsync()))
            .Code.ShouldBe(SufiFormsErrorCodes.HooshvareUnavailable);
    }

    [Fact]
    public async Task Creator_still_uses_hooshvare_when_it_is_registered()
    {
        var resolver = Substitute.For<IPlatformHooshvareResolver>();
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IFormDefinitionAppService>());
        services.AddSingleton(resolver);
        services.AddSingleton(Substitute.For<IHooshvareRuntimeAppService>());
        await using var provider = services.BuildServiceProvider();

        var creator = new AuthorizedCreator(Substitute.For<IFormDefinitionAppService>(), provider);
        try
        {
            await creator.BuildAsync(new FormCreatorBuildInput { Confirmed = true, Proposal = "Approved requirements" });
        }
        catch (Exception exception)
        {
            (exception as BusinessException)?.Code.ShouldNotBe(SufiFormsErrorCodes.HooshvareUnavailable);
        }

        await resolver.Received().GetRuntimeIdByKeyAsync(SufiFormsHooshvareKeys.FormCreator);
    }

    [Fact]
    public void Create_wizard_falls_back_to_manual_creation()
    {
        var cut = Render<FormCreateWizard>(parameters => parameters.Add(wizard => wizard.Open, true));

        cut.FindComponent<Stub<FormManualCreateWizard>>().ShouldNotBeNull();
        _messages.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public void Records_widget_renders_nothing()
    {
        var cut = Render<FormsHooshvareWidget>(parameters => parameters.Add(widget => widget.FormKey, "support-desk"));

        cut.Markup.Trim().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("/en/forms/support-desk", "en")]
    [InlineData("/fa/forms/support-desk", "fa")]
    [InlineData("/forms/support-desk", null)]
    [InlineData("/forms/public/support-desk", null)]
    [InlineData("/public/forms/support-desk", null)]
    [InlineData("/en/kb/visitor-support/fa", null)]
    public async Task Prefixed_public_form_route_selects_its_culture(string path, string? expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = path;

        var result = await new FormsRouteRequestCultureProvider().DetermineProviderCultureResult(context);

        (result?.UICultures[0].Value).ShouldBe(expected);
    }

    private sealed class AuthorizedCreator(IFormDefinitionAppService forms, IServiceProvider services)
        : FormCreatorAppService(forms, services)
    {
        protected override Task CheckOperationAsync(Guid? id) => Task.CompletedTask;
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new KeyLocalizer();
        public IStringLocalizer Create(string baseName, string location) => new KeyLocalizer();
    }

    private sealed class KeyLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, name, resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
