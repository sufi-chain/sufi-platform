using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class ChatComposerTypingTests
{
    [Fact]
    public async Task Keystrokes_raise_typing_and_leave_the_draft_callback_alone()
    {
        await using var ctx = CreateContext();
        var receiver = new object();
        var typing = new List<string>();
        var drafts = new List<string>();
        var composer = ctx.Render<ExposedComposer>(parameters => parameters
            .Add(component => component.TypingChanged, EventCallback.Factory.Create<string>(receiver, (string value) =>
            {
                typing.Add(value);
                return Task.CompletedTask;
            }))
            .Add(component => component.DraftMessageChanged, EventCallback.Factory.Create<string>(receiver, (string value) =>
            {
                drafts.Add(value);
                return Task.CompletedTask;
            }))).Instance;

        await composer.TypeAsync("h");
        await composer.TypeAsync("hi");

        Assert.Equal(new[] { "h", "hi" }, typing);
        Assert.Empty(drafts);
    }

    [Fact]
    public async Task Empty_value_after_send_does_not_raise_typing()
    {
        await using var ctx = CreateContext();
        var receiver = new object();
        var typing = new List<string>();
        var composer = ctx.Render<ExposedComposer>(parameters => parameters
            .Add(component => component.TypingChanged, EventCallback.Factory.Create<string>(receiver, (string value) =>
            {
                typing.Add(value);
                return Task.CompletedTask;
            }))).Instance;

        await composer.TypeAsync("hi");
        composer.NoteSend();
        await composer.TypeAsync(string.Empty);

        Assert.Equal(new[] { "hi" }, typing);
    }

    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddSingleton<ILogger<ChatComposerJsInterop>>(NullLogger<ChatComposerJsInterop>.Instance);
        ctx.Services.AddScoped<ChatComposerJsInterop>();
        return ctx;
    }

    private sealed class ExposedComposer : ChatComposer
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
        }

        public Task TypeAsync(string value) => OnShellDraftChangedAsync(value);

        public void NoteSend() => NoteOutgoingSend();
    }
}
