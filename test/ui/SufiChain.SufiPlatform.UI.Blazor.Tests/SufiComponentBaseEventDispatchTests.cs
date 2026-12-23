using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace SufiChain.SufiPlatform.UI.Blazor.Tests;

public class SufiComponentBaseEventDispatchTests : BunitContext
{
    [Fact]
    public async Task HandleEventAsync_Rerenders_WhenTheCallbackCompletesOffTheDispatcher()
    {
        var cut = Render<EventDispatchProbe>();
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        cut.Instance.Gate = gate;

        var click = cut.Find("button").ClickAsync(new MouseEventArgs());
        await cut.Instance.Entered.Task;

        await Task.Run(() => gate.SetResult(true));
        await click;

        cut.WaitForAssertion(() => Assert.Equal("done", cut.Find("span").TextContent));
        Assert.Equal(1, cut.Instance.Completions);
    }

    private sealed class EventDispatchProbe : SufiComponentBase
    {
        public TaskCompletionSource<bool>? Gate { get; set; }

        public TaskCompletionSource<bool> Entered { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int Completions { get; private set; }

        private string _status = "idle";

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "button");
            builder.AddAttribute(1, "onclick", EventCallback.Factory.Create(this, OnClickAsync));
            builder.AddContent(2, "Go");
            builder.CloseElement();

            builder.OpenElement(3, "span");
            builder.AddContent(4, _status);
            builder.CloseElement();
        }

        private async Task OnClickAsync()
        {
            Entered.TrySetResult(true);
            await Gate!.Task;
            Completions++;
            _status = "done";
        }
    }
}
