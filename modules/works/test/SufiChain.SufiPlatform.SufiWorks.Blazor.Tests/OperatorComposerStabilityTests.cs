using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Shouldly;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Pages.Admin.Console;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Typing;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

public class OperatorComposerStabilityTests : BunitContext
{
    public OperatorComposerStabilityTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupVoid("SufiBlazor.conversationComposer.setValue", _ => true).SetVoidResult();
        JSInterop.SetupVoid("SufiBlazor.conversationComposer.bindEnterToSend", _ => true);
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        Services.AddSingleton<ChatComposerJsInterop, SyncDisposableComposerJs>();
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    [Fact]
    public async Task OperatorComposer_TypedTextPersistsAcrossTypingChanged()
    {
        string? sent = null;
        var typing = new List<string>();
        var cut = RenderComposer(typing, body => sent = body);

        cut.Find("textarea").Input("h");
        cut.Find("textarea").Input("hi");
        cut.Find("textarea").Input("hi there");
        var composer = cut.FindComponent<ChatComposer>().Instance;
        cut.Render(parameters => parameters
            .Add(component => component.CanReply, true)
            .Add(component => component.SessionKey, cut.Instance.SessionKey)
            .Add(component => component.ChatSessionId, cut.Instance.ChatSessionId)
            .Add(component => component.DraftMessage, typing[^1])
            .Add(component => component.OnTyping, (Func<string, Task>)(value =>
            {
                typing.Add(value);
                return Task.CompletedTask;
            }))
            .Add(component => component.OnSend, EventCallback.Factory.Create<ChatComposerSendRequest>(this, request =>
            {
                sent = request.Body;
                return Task.CompletedTask;
            })));
        cut.FindComponent<ChatComposer>().Instance.ShouldBeSameAs(composer);

        typing.ShouldBe(new[] { "h", "hi", "hi there" });
        await cut.Find(".sb-conversation-composer__send").ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        sent.ShouldBe("hi there");
    }

    [Fact]
    public void OperatorComposer_InstanceNotReplacedWhileTyping()
    {
        var cut = RenderComposer([]);
        var composer = cut.FindComponent<ChatComposer>().Instance;

        cut.Find("textarea").Input("h");
        cut.Find("textarea").Input("hello");
        cut.Render(parameters => parameters
            .Add(component => component.CanReply, true)
            .Add(component => component.SessionKey, cut.Instance.SessionKey)
            .Add(component => component.ChatSessionId, cut.Instance.ChatSessionId)
            .Add(component => component.DraftMessage, "hello")
            .Add(component => component.OnTyping, (Func<string, Task>)(_ => Task.CompletedTask))
            .Add(component => component.OnSend, EventCallback.Factory.Create<ChatComposerSendRequest>(this, _ => Task.CompletedTask)));

        cut.FindComponent<ChatComposer>().Instance.ShouldBeSameAs(composer);
    }

    [Fact]
    public async Task OperatorComposer_SendSendsTypedText()
    {
        string? sent = null;
        var cut = RenderComposer([], body => sent = body);

        cut.Find("textarea").Input("سلام دنیا");
        await cut.Find(".sb-conversation-composer__send").ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        sent.ShouldBe("سلام دنیا");
    }

    [Fact]
    public async Task OperatorComposer_EmojiThenTyping_BothKept()
    {
        string? sent = null;
        var cut = RenderComposer([], body => sent = body);

        cut.Find("textarea").Input("hi");
        cut.Find("textarea").Input("hi 😀");
        cut.Find("textarea").Input("hi 😀 سلام");
        await cut.Find(".sb-conversation-composer__send").ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        sent.ShouldBe("hi 😀 سلام");
    }

    [Fact]
    public void OperatorComposer_SessionSwitch_DraftNotLeakedAcrossSessions()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var cut = Render<OperatorReplyComposer>(parameters => parameters
            .Add(component => component.CanReply, true)
            .Add(component => component.SessionKey, first)
            .Add(component => component.ChatSessionId, Guid.NewGuid())
            .Add(component => component.DraftMessage, string.Empty));

        cut.Find("textarea").Input("secret draft");
        var firstComposer = cut.FindComponent<ChatComposer>().Instance;

        cut.Render(parameters => parameters
            .Add(component => component.CanReply, true)
            .Add(component => component.SessionKey, second)
            .Add(component => component.ChatSessionId, Guid.NewGuid())
            .Add(component => component.DraftMessage, string.Empty));

        cut.FindComponent<ChatComposer>().Instance.ShouldNotBeSameAs(firstComposer);
        cut.Find("textarea").GetAttribute("value").ShouldBe(string.Empty);
        cut.Markup.ShouldNotContain("secret draft");
    }

    [Fact]
    public void OperatorTyping_StillPublishedAndThrottled()
    {
        var start = DateTime.Parse("2026-11-27T12:00:00Z").ToUniversalTime();
        LiveChatTypingThrottle.ShouldSend(true, previouslySent: false, start, DateTime.MinValue, TimeSpan.FromSeconds(3))
            .ShouldBeTrue();
        LiveChatTypingThrottle.ShouldSend(true, previouslySent: true, start.AddSeconds(1), start, TimeSpan.FromSeconds(3))
            .ShouldBeFalse();
        LiveChatTypingThrottle.ShouldSend(false, previouslySent: true, start.AddSeconds(1), start, TimeSpan.FromSeconds(3))
            .ShouldBeTrue();
    }

    [Fact]
    public void OperatorComposer_SessionChange_ClearsTheParentDraft()
    {
        var console = new ReplyDraftHarness();
        console.SetDraft("still typing");
        console.Adopt(new LiveChatSessionDto { Id = Guid.NewGuid() });
        console.Reply.ShouldBe(string.Empty);

        console.SetDraft("kept");
        var same = Guid.NewGuid();
        console.Adopt(new LiveChatSessionDto { Id = same });
        console.SetDraft("kept");
        console.Adopt(new LiveChatSessionDto { Id = same });
        console.Reply.ShouldBe("kept");
    }

    [Fact]
    public void Operator_console_composer_is_outside_AuthorizeView()
    {
        var razor = File.ReadAllText(FindOperatorConsole());
        var start = razor.IndexOf("livechat-operator-console__composer-host", StringComparison.Ordinal);
        var end = razor.IndexOf("livechat-operator-console__profile", start, StringComparison.Ordinal);
        var slice = razor[start..end];
        slice.ShouldContain("OperatorReplyComposer");
        slice.ShouldNotContain("AuthorizeView");
        slice.ShouldNotContain("ChatComposer ");
    }

    private IRenderedComponent<OperatorReplyComposer> RenderComposer(List<string> typing, Action<string>? onSend = null)
    {
        var sessionKey = Guid.NewGuid();
        var chatSessionId = Guid.NewGuid();
        return Render<OperatorReplyComposer>(parameters => parameters
            .Add(component => component.CanReply, true)
            .Add(component => component.SessionKey, sessionKey)
            .Add(component => component.ChatSessionId, chatSessionId)
            .Add(component => component.DraftMessage, string.Empty)
            .Add(component => component.OnTyping, (Func<string, Task>)(value =>
            {
                typing.Add(value);
                return Task.CompletedTask;
            }))
            .Add(component => component.OnSend, EventCallback.Factory.Create<ChatComposerSendRequest>(this, request =>
            {
                onSend?.Invoke(request.Body);
                return Task.CompletedTask;
            })));
    }

    private static string FindOperatorConsole()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(
                dir.FullName,
                "modules",
                "works",
                "src",
                "SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor",
                "Pages",
                "Admin",
                "Console",
                "OperatorConsole.razor");
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("OperatorConsole.razor");
    }

    private sealed class ReplyDraftHarness : OperatorConsole
    {
        public string Reply => ReplyDraft;

        public void SetDraft(string value) => SetReplyDraft(value);

        public void Adopt(LiveChatSessionDto? session) => AdoptSelectedSession(session);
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

    private sealed class SyncDisposableComposerJs : ChatComposerJsInterop, IDisposable
    {
        public SyncDisposableComposerJs(IJSRuntime jsRuntime, ILogger<ChatComposerJsInterop> logger)
            : base(jsRuntime, logger)
        {
        }

        public void Dispose()
        {
        }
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
