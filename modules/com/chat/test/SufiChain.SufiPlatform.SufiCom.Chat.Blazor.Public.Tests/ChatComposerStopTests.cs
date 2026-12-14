using System.Reflection;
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
/// CMSAI-29: a Hooshvare turn keeps the parent IsSending flag false, so Stop used to
/// disappear while the spinner was still on. Parameters are supplied through bUnit so
/// the test does not assign component parameters from outside the component.
/// </summary>
public class ChatComposerStopTests
{
    [Fact]
    public async Task Hooshvare_Stop_is_visible_during_the_pending_send_and_invokes_OnStop()
    {
        await using var ctx = CreateContext();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var stopped = 0;
        var onStop = EventCallback.Factory.Create(new object(), () => stopped++);
        var onSend = EventCallback.Factory.Create<ChatComposerSendRequest>(new object(), () => gate.Task);
        var cut = RenderComposer(ctx, ChatComposerProfile.Hooshvare, onStop, onSend);
        var composer = cut.Instance;

        await composer.TypeAsync("rewrite the hero");
        var send = composer.SendAsync(new SbConversationSendRequest { Body = "rewrite the hero" });
        await WaitUntilAsync(() => composer.ComposerReportsSending);

        Assert.True(composer.ComposerReportsSending);
        Assert.False(composer.IsSending);
        Assert.True(composer.StopIsOffered);

        await composer.StopAsync();
        Assert.Equal(1, stopped);

        gate.TrySetResult();
        await send;

        Assert.False(composer.StopIsOffered);
        Assert.False(composer.ComposerReportsSending);
        Assert.Equal("rewrite the hero", composer.Draft);
    }

    [Fact]
    public async Task LiveChat_Stop_stays_tied_to_IsSending()
    {
        await using var ctx = CreateContext();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var onStop = EventCallback.Factory.Create(new object(), () => { });
        var onSend = EventCallback.Factory.Create<ChatComposerSendRequest>(new object(), () => gate.Task);
        var cut = RenderComposer(ctx, ChatComposerProfile.LiveChatVisitor, onStop, onSend);
        var composer = cut.Instance;

        await composer.TypeAsync("hello");
        var send = composer.SendAsync(new SbConversationSendRequest { Body = "hello" });
        await WaitUntilAsync(() => composer.ComposerReportsSending);

        Assert.True(composer.ComposerReportsSending);
        Assert.False(composer.StopIsOffered);

        SetComposerParameters(cut, ChatComposerProfile.LiveChatVisitor, onStop, onSend, isSending: true);
        Assert.True(composer.StopIsOffered);

        gate.TrySetResult();
        await send;
    }

    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddSingleton<ILogger<ChatComposerJsInterop>>(NullLogger<ChatComposerJsInterop>.Instance);
        ctx.Services.AddScoped<ChatComposerJsInterop>();
        return ctx;
    }

    private static IRenderedComponent<ExposedComposer> RenderComposer(
        BunitContext ctx,
        ChatComposerProfile profile,
        EventCallback onStop,
        EventCallback<ChatComposerSendRequest> onSend)
    {
        return ctx.Render<ExposedComposer>(parameters => AddComposerParameters(parameters, profile, onStop, onSend, isSending: false));
    }

    private static void SetComposerParameters(
        IRenderedComponent<ExposedComposer> cut,
        ChatComposerProfile profile,
        EventCallback onStop,
        EventCallback<ChatComposerSendRequest> onSend,
        bool isSending)
    {
        // bUnit 2 renamed SetParametersAndRender to Render on an already rendered component.
        cut.Render(parameters => AddComposerParameters(parameters, profile, onStop, onSend, isSending));
    }

    private static void AddComposerParameters(
        ComponentParameterCollectionBuilder<ExposedComposer> parameters,
        ChatComposerProfile profile,
        EventCallback onStop,
        EventCallback<ChatComposerSendRequest> onSend,
        bool isSending)
    {
        parameters
            .Add(component => component.Profile, profile)
            .Add(component => component.OnStop, onStop)
            .Add(component => component.OnSend, onSend)
            .Add(component => component.IsSending, isSending);
    }

    private static async Task WaitUntilAsync(Func<bool> ready)
    {
        for (var i = 0; i < 50 && !ready(); i++)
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

        public new Task StopAsync() => base.StopAsync();

        public bool StopIsOffered => CanStop;

        public bool ComposerReportsSending => ComposerIsSending;

        public string Draft =>
            (string)typeof(ChatComposer).GetField("_draft", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(this)!;
    }
}
