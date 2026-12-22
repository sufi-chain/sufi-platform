using System.Globalization;
using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

/// <summary>
/// CMS docked panel: a completed reply is in the bubble without a reload.
/// </summary>
public class HooshvareEditorBubbleReplyTests : BunitContext
{
    public HooshvareEditorBubbleReplyTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IStringLocalizerFactory>(new TestLocalizerFactory());
        Services.AddTransient(typeof(IStringLocalizer<>), typeof(StringLocalizer<>));
        ComponentFactories.AddStub<ChatComposer>();
        ComponentFactories.AddStub<ChatAssistantThinkingBubble>();
    }

    [Fact]
    public void A_completed_reply_stays_in_the_docked_bubble()
    {
        const string reply = "The section was updated.";
        var cut = Render<HooshvareEditorBubble>(parameters => parameters
            .Add(component => component.ReplyPreview, reply)
            .Add(component => component.ShowContextUsage, false)
            .Add(component => component.State, new ChatMessengerState())
            .Add(component => component.OnOpenConversation, EventCallback.Factory.Create(this, () => Task.CompletedTask)));

        Assert.Contains(reply, cut.Markup);
        Assert.Contains("Hooshvare:OpenConversation", cut.Markup);
        cut.Render();
        Assert.Contains(reply, cut.Markup);
    }

    [Fact]
    public void A_failed_turn_shows_the_notice_instead_of_an_empty_bubble()
    {
        const string error = "AI provider authorization failed: check the workspace API key.";
        var cut = Render<HooshvareEditorBubble>(parameters => parameters
            .Add(component => component.ReplyPreview, error)
            .Add(component => component.ReplyPreviewIsNotice, true)
            .Add(component => component.ShowContextUsage, false)
            .Add(component => component.State, new ChatMessengerState()));

        Assert.Contains(error, cut.Markup);
        cut.Render();
        Assert.Contains(error, cut.Markup);
        Assert.DoesNotContain("pending_confirmation", cut.Markup);
        Assert.DoesNotContain("FormAttached", cut.Markup);
    }

    private sealed class TestLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new TestLocalizer();

        public IStringLocalizer Create(string baseName, string location) => new TestLocalizer();
    }

    private sealed class TestLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(CultureInfo.InvariantCulture, name, arguments));

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
