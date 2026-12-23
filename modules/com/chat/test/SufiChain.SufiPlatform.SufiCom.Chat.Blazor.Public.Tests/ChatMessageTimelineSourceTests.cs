using Bunit;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

/// <summary>
/// Pins #386: an empty non-null <see cref="ChatMessengerState"/> must not hide a filled
/// <see cref="ChatMessageTimeline.Messages"/> parameter.
/// </summary>
public class ChatMessageTimelineSourceTests
{
    [Fact]
    public void Timeline_module_url_is_root_absolute()
    {
        Assert.StartsWith("/_content/", ChatMessageTimelineJsInterop.ModuleUrl, StringComparison.Ordinal);
        Assert.DoesNotContain("./_content/", ChatMessageTimelineJsInterop.ModuleUrl, StringComparison.Ordinal);
        Assert.Contains("chat-message-timeline.js", ChatMessageTimelineJsInterop.ModuleUrl, StringComparison.Ordinal);
    }

    [Fact]
    public void Composer_module_url_is_root_absolute()
    {
        Assert.StartsWith("/_content/", ChatComposerJsInterop.ModuleUrl, StringComparison.Ordinal);
        Assert.DoesNotContain("./_content/", ChatComposerJsInterop.ModuleUrl, StringComparison.Ordinal);
        Assert.Contains("chat-composer.js", ChatComposerJsInterop.ModuleUrl, StringComparison.Ordinal);
        Assert.Contains("chat-composer-v3", ChatComposerJsInterop.ModuleUrl, StringComparison.Ordinal);
        Assert.Contains("chat-message-timeline-v4", ChatMessageTimelineJsInterop.ModuleUrl, StringComparison.Ordinal);

        var composerJs = File.ReadAllText(FindRepoFile(
            "modules", "com", "chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public", "wwwroot", "js", "chat-composer.js"));
        Assert.DoesNotContain("console.debug", composerJs, StringComparison.Ordinal);
        Assert.DoesNotContain("console.info", composerJs, StringComparison.Ordinal);
        Assert.DoesNotContain("DEBUG:", composerJs, StringComparison.Ordinal);

        var timelineJs = File.ReadAllText(FindRepoFile(
            "modules", "com", "chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public", "wwwroot", "js", "chat-message-timeline.js"));
        Assert.DoesNotContain("console.info", timelineJs, StringComparison.Ordinal);
    }

    private static string FindRepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }

    [Fact]
    public void Empty_messenger_state_does_not_hide_parameter_messages()
    {
        var messages = CreateMessages(3);
        var rendered = RenderTimeline(parameters => parameters
            .Add(component => component.Messages, messages)
            .Add(component => component.MessengerState, new ChatMessengerState()))
            .ExposeTimelineMessages();

        Assert.Equal(3, rendered.Count);
        Assert.Equal(messages.Select(m => m.Id), rendered.Select(m => m.Id));
    }

    [Fact]
    public void Parameter_messages_render_when_messenger_state_is_null()
    {
        var messages = CreateMessages(3);
        var rendered = RenderTimeline(parameters => parameters
            .Add(component => component.Messages, messages))
            .ExposeTimelineMessages();

        Assert.Equal(3, rendered.Count);
        Assert.Equal(messages.Select(m => m.Id), rendered.Select(m => m.Id));
    }

    [Fact]
    public void Non_empty_messenger_state_wins_over_parameter_messages()
    {
        var parameterMessages = CreateMessages(3);
        var state = new ChatMessengerState();
        state.ReplaceMessages(CreateMessages(2));

        var rendered = RenderTimeline(parameters => parameters
            .Add(component => component.Messages, parameterMessages)
            .Add(component => component.MessengerState, state))
            .ExposeTimelineMessages();

        Assert.Equal(2, rendered.Count);
        Assert.Equal(state.Messages.Select(m => m.Id), rendered.Select(m => m.Id));
    }

    [Fact]
    public void Empty_messenger_state_alone_stays_empty()
    {
        var rendered = RenderTimeline(parameters => parameters
            .Add(component => component.Messages, Enumerable.Empty<ChatMessageDto>())
            .Add(component => component.MessengerState, new ChatMessengerState()))
            .ExposeTimelineMessages();

        Assert.Empty(rendered);
    }

    [Fact]
    public void Operator_support_timeline_labels_visitor_with_display_name_not_you()
    {
        var timeline = RenderTimeline(parameters => parameters
            .Add(component => component.Layout, ChatTimelineLayoutKind.Support)
            .Add(component => component.Session, new ChatSessionDto
            {
                ConversationKind = ConversationKind.Support,
                Participants =
                [
                    new ChatParticipantDto
                    {
                        ParticipantKind = ChatMessageSenderKind.Visitor,
                        DisplayName = "Sara Guest",
                        JoinedAt = DateTime.UtcNow
                    }
                ]
            }));

        var label = timeline.ExposeSenderLabel(new ChatTimelineMessage
        {
            Id = Guid.NewGuid(),
            SenderKind = ChatMessageSenderKind.Visitor,
            Body = "hello",
            IsOwn = false
        });

        Assert.Equal("Sara Guest", label);
        Assert.DoesNotContain("You", label, StringComparison.OrdinalIgnoreCase);
    }

    private static TimelineHarness RenderTimeline(Action<ComponentParameterCollectionBuilder<TimelineHarness>> parameters)
    {
        var ctx = new BunitContext();
        ctx.Services.AddSingleton<ILogger<ChatMessageTimelineJsInterop>>(NullLogger<ChatMessageTimelineJsInterop>.Instance);
        ctx.Services.AddScoped<ChatMessageTimelineJsInterop>();
        return ctx.Render(parameters).Instance;
    }

    private static List<ChatMessageDto> CreateMessages(int count)
    {
        var messages = new List<ChatMessageDto>(count);
        for (var i = 0; i < count; i++)
        {
            messages.Add(new ChatMessageDto
            {
                Id = Guid.NewGuid(),
                Body = $"message-{i}",
                SenderKind = ChatMessageSenderKind.Visitor,
                CreationTime = DateTime.UtcNow.AddMinutes(i)
            });
        }

        return messages;
    }

    private sealed class TimelineHarness : ChatMessageTimeline
    {
        public TimelineHarness()
        {
            LocalizationResource = typeof(DefaultResource);
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
        }

        protected override Task OnAfterRenderAsync(bool firstRender) => Task.CompletedTask;

        public IReadOnlyList<ChatTimelineMessage> ExposeTimelineMessages() => GetTimelineMessages();

        public string ExposeSenderLabel(ChatTimelineMessage message) => GetSenderLabel(message);
    }
}
