using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Shouldly;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Pages.Public;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

public class VisitorChatWelcomeTests : BunitContext
{
    public VisitorChatWelcomeTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
    }

    [Fact]
    public void Welcome_renders_once_as_plain_text()
    {
        const string welcome = "<b>QA-WELCOME-1123</b>";
        var messages = new List<ChatMessageDto>
        {
            new()
            {
                Body = "The assistant already said this."
            }
        };

        LiveChatStaticWelcome.VisibleText(welcome, messages).ShouldBe(welcome);
        LiveChatStaticWelcome.VisibleText("   ", messages).ShouldBeNull();
        LiveChatStaticWelcome.VisibleText(welcome, [new ChatMessageDto { Body = welcome }]).ShouldBeNull();

        var cut = Render<LiveChatPlainWelcome>(parameters => parameters.Add(component => component.Text, welcome));

        cut.FindAll(".livechat-static-welcome").Count.ShouldBe(1);
        cut.Markup.ShouldContain("&lt;b&gt;QA-WELCOME-1123&lt;/b&gt;");
        cut.Markup.ShouldNotContain("<b>QA-WELCOME-1123</b>");

        cut.Render(parameters => parameters.Add(component => component.Text, welcome));
        cut.FindAll(".livechat-static-welcome").Count.ShouldBe(1);
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new KeyLocalizer();

        public IStringLocalizer Create(string baseName, string location) => new KeyLocalizer();
    }

    private sealed class KeyLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name);

        public LocalizedString this[string name, params object[] arguments] => new(name, name);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);

        public LocalizedString this[string name, params object[] arguments] => new(name, name);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
