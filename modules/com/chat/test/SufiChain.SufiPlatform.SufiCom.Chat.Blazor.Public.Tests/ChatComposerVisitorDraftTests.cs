using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiBlazor.Components.Conversation;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

/// <summary>
/// AGT-08: the visitor composer keeps the typed text until the host accepts the send.
/// </summary>
public class ChatComposerVisitorDraftTests
{
    [Fact]
    public async Task Failed_send_keeps_the_visitor_draft()
    {
        await using var ctx = new BunitContext();
        ctx.Services.AddSingleton<ILogger<ChatComposerJsInterop>>(NullLogger<ChatComposerJsInterop>.Instance);
        ctx.Services.AddScoped<ChatComposerJsInterop>();
        var composer = ctx.Render<ExposedComposer>(parameters => parameters
            .Add(c => c.Profile, ChatComposerProfile.LiveChatVisitor)
            .Add(c => c.OnSend, EventCallback.Factory.Create<ChatComposerSendRequest>(new object(),
                (ChatComposerSendRequest _) => throw new InvalidOperationException("send failed"))))
            .Instance;

        await composer.TypeAsync("hello visitor");
        await composer.SendAsync(new SbConversationSendRequest { Body = "hello visitor" });

        Assert.Equal("hello visitor", composer.Draft);
    }

    [Fact]
    public async Task Successful_send_clears_the_visitor_draft_after_the_host()
    {
        await using var ctx = new BunitContext();
        ctx.Services.AddSingleton<ILogger<ChatComposerJsInterop>>(NullLogger<ChatComposerJsInterop>.Instance);
        ctx.Services.AddScoped<ChatComposerJsInterop>();
        string? draftDuringHost = null;
        ExposedComposer? composer = null;
        composer = ctx.Render<ExposedComposer>(parameters => parameters
            .Add(c => c.Profile, ChatComposerProfile.LiveChatVisitor)
            .Add(c => c.OnSend, EventCallback.Factory.Create<ChatComposerSendRequest>(new object(),
                (ChatComposerSendRequest _) =>
                {
                    draftDuringHost = composer!.Draft;
                    return Task.CompletedTask;
                })))
            .Instance;

        await composer.TypeAsync("hello visitor");
        await composer.SendAsync(new SbConversationSendRequest { Body = "hello visitor" });

        Assert.Equal("hello visitor", draftDuringHost);
        Assert.Equal(string.Empty, composer.Draft);
    }

    private sealed class ExposedComposer : ChatComposer
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
        }

        public Task TypeAsync(string value) => OnShellDraftChangedAsync(value);

        public Task SendAsync(SbConversationSendRequest request) => OnShellSendAsync(request);

        public string Draft =>
            (string)typeof(ChatComposer)
                .GetField("_draft", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .GetValue(this)!;

        protected override Task HandleErrorAsync(Exception exception) => Task.CompletedTask;
    }
}
