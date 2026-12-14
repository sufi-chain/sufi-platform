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
/// HDL-15: Enter and the Send button share one shell path. The shell clears the draft
/// before it calls the host, so the second gesture arrives with an empty body.
/// The visitor widget uses this same composer.
/// </summary>
public class ChatComposerEnterClickTests
{
    [Fact]
    public async Task Enter_then_click_sends_the_text_once()
    {
        await AssertOneSendAsync(secondBody: string.Empty);
    }

    [Fact]
    public async Task Click_then_enter_sends_the_text_once()
    {
        await AssertOneSendAsync(secondBody: string.Empty);
    }

    private static async Task AssertOneSendAsync(string secondBody)
    {
        await using var ctx = new BunitContext();
        ctx.Services.AddSingleton<ILogger<ChatComposerJsInterop>>(NullLogger<ChatComposerJsInterop>.Instance);
        ctx.Services.AddScoped<ChatComposerJsInterop>();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var bodies = new List<string>();
        var composer = ctx.Render<ExposedComposer>(parameters => parameters
            .Add(component => component.OnSend, EventCallback.Factory.Create<ChatComposerSendRequest>(new object(), async (ChatComposerSendRequest request) =>
            {
                bodies.Add(request.Body);
                await gate.Task;
            }))).Instance;

        await composer.TypeAsync("hello");
        var first = composer.SendAsync(new SbConversationSendRequest { Body = "hello" });
        await WaitForSendAsync(bodies);
        var second = composer.SendAsync(new SbConversationSendRequest { Body = secondBody });
        gate.TrySetResult();

        await first;
        await second;

        Assert.Equal(new[] { "hello" }, bodies);
    }

    private static async Task WaitForSendAsync(List<string> bodies)
    {
        for (var i = 0; i < 50 && bodies.Count == 0; i++)
        {
            await Task.Delay(10);
        }
    }

    private sealed class ExposedComposer : ChatComposer
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
        }

        public Task TypeAsync(string value) => OnShellDraftChangedAsync(value);

        public Task SendAsync(SbConversationSendRequest request) => OnShellSendAsync(request);
    }
}
