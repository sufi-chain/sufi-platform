using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

/// <summary>#340: the docked panel shows the reply from the conversation, set as soon as the reply arrives.</summary>
public class CmsHooshvareConversationReplyTests
{
    private readonly IHooshvareRuntimeAppService _runtime = Substitute.For<IHooshvareRuntimeAppService>();
    private readonly ICmsPendingActionAppService _pendingActions = Substitute.For<ICmsPendingActionAppService>();

    private CmsHooshvareConversation Create() => CreateConversation(_runtime, _pendingActions);

    internal static CmsHooshvareConversation CreateConversation(
        IHooshvareRuntimeAppService runtime,
        ICmsPendingActionAppService? pendingActions = null,
        IChatSessionAppService? sessions = null,
        IChatMessageAppService? messages = null,
        HooshvareCatalogItemDto? catalogItem = null)
    {
        var _runtime = runtime;
        var _pendingActions = pendingActions ?? Substitute.For<ICmsPendingActionAppService>();
        var resolver = Substitute.For<ISufiCMSHooshvareResolver>();
        resolver.ResolveRuntimeIdAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Guid.NewGuid());
        var catalog = Substitute.For<IHooshvareCatalogAppService>();
        catalog.GetAsync(Arg.Any<Guid>()).Returns(catalogItem ?? new HooshvareCatalogItemDto { WorkspaceId = Guid.NewGuid() });
        var capabilities = Substitute.For<IChatComposerCapabilitiesAppService>();
        capabilities.GetAsync(Arg.Any<Guid?>()).Returns(new ChatComposerCapabilitiesDto());

        return new CmsHooshvareConversation(
            _runtime,
            resolver,
            catalog,
            capabilities,
            sessions ?? Substitute.For<IChatSessionAppService>(),
            _pendingActions,
            Substitute.For<IChatHubClientService>(),
            NullLogger.Instance,
            SufiCMSHooshvareKeys.Writer,
            messages);
    }

    private void ReplyWith(string message)
    {
        _runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = message });
    }

    [Fact]
    public async Task Stop_cancels_the_turn_and_a_late_result_is_not_applied()
    {
        var release = new TaskCompletionSource<HooshvareRuntimeResultDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                started.TrySetResult();
                return release.Task;
            });
        _pendingActions.GetListAsync(Arg.Any<GetCmsPendingActionsInput>())
            .Returns(new System.Collections.Generic.List<CmsPendingActionDto>());
        var conversation = Create();

        var send = conversation.SendAsync(
            new ChatComposerSendRequest { Body = "add a section" },
            new System.Collections.Generic.Dictionary<string, string>(),
            "failed");
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));

        conversation.Stop("Stopped.");
        release.TrySetResult(new HooshvareRuntimeResultDto { Message = "late section proposal" });
        var ok = await send.WaitAsync(TimeSpan.FromSeconds(5));

        ok.ShouldBeFalse();
        conversation.LatestReply.ShouldBeNull();
        conversation.State.IsWaitingForAiResponse.ShouldBeFalse();
        conversation.State.Messages.ShouldContain(message => message.Body == "Stopped.");
        conversation.State.Messages.ShouldNotContain(message => message.Body == "late section proposal");
    }

    [Fact]
    public async Task Reply_is_published_for_the_docked_panel()
    {
        ReplyWith("عنوان پیشنهادی ذخیره شد.");
        _pendingActions.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()).Returns(new System.Collections.Generic.List<CmsPendingActionDto>());
        var conversation = Create();
        var raised = 0;
        conversation.ReplyReceived += () => raised++;

        var ok = await conversation.SendAsync(new ChatComposerSendRequest { Body = "سئو" }, new System.Collections.Generic.Dictionary<string, string>(), "failed");

        ok.ShouldBeTrue();
        conversation.LatestReply.ShouldBe("عنوان پیشنهادی ذخیره شد.");
        conversation.LatestReplyHasActions.ShouldBeFalse();
        conversation.State.IsWaitingForAiResponse.ShouldBeFalse();
        raised.ShouldBe(1);
    }

    [Fact]
    public async Task ReplyReceived_fires_before_slow_pending_action_attach_completes()
    {
        // CMSAI-02: AttachNewActionsAsync must not delay the docked preview / ready state.
        ReplyWith("پاسخ آماده است.");
        var attachStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attachRelease = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _pendingActions.GetListAsync(Arg.Any<GetCmsPendingActionsInput>())
            .Returns(_ =>
            {
                attachStarted.TrySetResult();
                return attachRelease.Task.ContinueWith(
                    _ => new System.Collections.Generic.List<CmsPendingActionDto>(),
                    TaskScheduler.Default);
            });

        var conversation = Create();
        string? previewAtReplyReceived = null;
        var waitingAtReplyReceived = true;
        var replyReceived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        conversation.ReplyReceived += () =>
        {
            previewAtReplyReceived = conversation.LatestReply;
            waitingAtReplyReceived = conversation.State.IsWaitingForAiResponse;
            replyReceived.TrySetResult();
        };

        var sendTask = conversation.SendAsync(
            new ChatComposerSendRequest { Body = "write" },
            new System.Collections.Generic.Dictionary<string, string>(),
            "failed");

        await replyReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        previewAtReplyReceived.ShouldBe("پاسخ آماده است.");
        waitingAtReplyReceived.ShouldBeFalse();
        conversation.LatestReply.ShouldBe("پاسخ آماده است.");
        conversation.State.IsWaitingForAiResponse.ShouldBeFalse();

        // Attach may still be in flight; releasing it must not be required for the preview.
        attachRelease.TrySetResult();
        var ok = await sendTask.WaitAsync(TimeSpan.FromSeconds(5));
        ok.ShouldBeTrue();
        await attachStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Failed_card_lookup_still_shows_the_reply_and_ends_the_wait()
    {
        ReplyWith("بخش را بازنویسی کردم.");
        _pendingActions.When(x => x.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()))
            .Do(_ => throw new InvalidOperationException("lookup failed"));
        var conversation = Create();

        var ok = await conversation.SendAsync(new ChatComposerSendRequest { Body = "rewrite" }, new System.Collections.Generic.Dictionary<string, string>(), "failed");

        ok.ShouldBeTrue();
        conversation.LatestReply.ShouldBe("بخش را بازنویسی کردم.");
        conversation.State.IsWaitingForAiResponse.ShouldBeFalse();
    }

    [Fact]
    public async Task Sending_again_or_dismissing_clears_the_previous_reply()
    {
        ReplyWith("first");
        _pendingActions.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()).Returns(new System.Collections.Generic.List<CmsPendingActionDto>());
        var conversation = Create();
        await conversation.SendAsync(new ChatComposerSendRequest { Body = "one" }, new System.Collections.Generic.Dictionary<string, string>(), "failed");

        conversation.DismissLatestReply();
        conversation.LatestReply.ShouldBeNull();
        conversation.LatestReplyIsNotice.ShouldBeFalse();

        _runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns<HooshvareRuntimeResultDto>(_ => throw new InvalidOperationException("runtime down"));
        var ok = await conversation.SendAsync(new ChatComposerSendRequest { Body = "two" }, new System.Collections.Generic.Dictionary<string, string>(), "failed");

        ok.ShouldBeFalse();
        // #340: the previous reply is gone, and the failed attempt shows its reason instead of leaving the panel blank.
        conversation.LatestReply.ShouldBe("failed");
        conversation.LatestReplyIsNotice.ShouldBeTrue();
        conversation.State.IsWaitingForAiResponse.ShouldBeFalse();
    }

    [Fact]
    public async Task Failed_turn_surfaces_the_reason_in_the_panel_instead_of_a_blank_one()
    {
        // #340: the timeline drops the ephemeral notice, so the reason must reach the docked panel too.
        const string notice = "دستیار نتوانست پاسخ دهد. دوباره تلاش کنید.";
        _runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns<HooshvareRuntimeResultDto>(_ => throw new InvalidOperationException("runtime down"));
        var conversation = Create();
        var raised = 0;
        conversation.ReplyReceived += () => raised++;

        var ok = await conversation.SendAsync(
            new ChatComposerSendRequest { Body = "یک بخش تماس با ما اضافه کن" },
            new System.Collections.Generic.Dictionary<string, string>(),
            notice);

        ok.ShouldBeFalse();
        conversation.LatestReply.ShouldBe(notice);
        conversation.LatestReplyIsNotice.ShouldBeTrue();
        conversation.LatestReplyHasActions.ShouldBeFalse();
        raised.ShouldBe(1);
        conversation.State.IsWaitingForAiResponse.ShouldBeFalse();
        // The failure is still recorded in the transcript the timeline reads (as an ephemeral notice).
        conversation.State.Messages.ShouldContain(message => message.Body == notice);
    }

    [Fact]
    public async Task Writer_free_request_and_seo_shortcut_show_the_fake_route_reply()
    {
        SufiCMSHooshvareKeys.Shortcuts.Writer.SeoMeta.ShouldNotBeNullOrWhiteSpace();
        SufiCMSHooshvareKeys.Writer.ShouldBe("SufiCMS:Writer");
        ReplyWith("SEO title and description saved.");
        _pendingActions.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()).Returns(new System.Collections.Generic.List<CmsPendingActionDto>());
        var conversation = Create();

        var free = await conversation.SendAsync(
            new ChatComposerSendRequest { Body = "Write the opening paragraph." },
            new System.Collections.Generic.Dictionary<string, string>(),
            "failed");
        free.ShouldBeTrue();
        conversation.LatestReply.ShouldBe("SEO title and description saved.");

        ReplyWith("Suggested SEO title.");
        var seo = await conversation.SendAsync(
            new ChatComposerSendRequest { Body = SufiCMSHooshvareKeys.Shortcuts.Writer.SeoMeta },
            new System.Collections.Generic.Dictionary<string, string>(),
            "failed");

        seo.ShouldBeTrue();
        conversation.LatestReply.ShouldBe("Suggested SEO title.");
        conversation.LatestReplyIsNotice.ShouldBeFalse();
    }

    [Fact]
    public async Task An_unauthorized_provider_shows_the_workspace_key_message()
    {
        const string authorization = "AI provider authorization failed: check the workspace API key.";
        _runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns<HooshvareRuntimeResultDto>(_ => throw new BusinessException(CmsHooshvareTurnPolicy.ProviderAuthorizationFailed)
                .WithData("StatusCode", 401));
        var conversation = Create();

        var ok = await conversation.SendAsync(
            new ChatComposerSendRequest { Body = "write the page" },
            new System.Collections.Generic.Dictionary<string, string>(),
            ex => CmsHooshvareTurnPolicy.TurnFailureText(
                ex,
                key => key == CmsHooshvareTurnPolicy.ProviderAuthorizationFailed ? authorization : "generic",
                "CmsHooshvare:ReplyFailed"));

        ok.ShouldBeFalse();
        conversation.LatestReply.ShouldBe(authorization);
        conversation.LatestReplyIsNotice.ShouldBeTrue();
    }

    [Fact]
    public async Task A_failed_turn_is_not_replayed_to_the_model_as_something_the_assistant_said()
    {
        const string notice = "دستیار نتوانست پاسخ دهد. دوباره تلاش کنید.";
        _runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns<HooshvareRuntimeResultDto>(_ => throw new InvalidOperationException("runtime down"));
        var conversation = Create();
        await conversation.SendAsync(new ChatComposerSendRequest { Body = "first try" }, new System.Collections.Generic.Dictionary<string, string>(), notice);

        HooshvareRuntimeRequestDto? nextRequest = null;
        _pendingActions.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()).Returns(new System.Collections.Generic.List<CmsPendingActionDto>());
        _runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns<HooshvareRuntimeResultDto>(call =>
            {
                nextRequest = call.Arg<HooshvareRuntimeRequestDto>();
                return new HooshvareRuntimeResultDto { Message = "ok" };
            });

        var succeeded = await conversation.SendAsync(new ChatComposerSendRequest { Body = "second try" }, new System.Collections.Generic.Dictionary<string, string>(), notice);

        succeeded.ShouldBeTrue();
        nextRequest.ShouldNotBeNull();
        nextRequest!.ConversationHistory.ShouldNotContain(message => message.Content == notice);
        // A real reply replaces the failure notice, and the flag clears with it.
        conversation.LatestReply.ShouldBe("ok");
        conversation.LatestReplyIsNotice.ShouldBeFalse();
    }

    [Fact]
    public async Task A_copied_confirmation_status_is_shown_as_a_warning()
    {
        const string warning = "This change is waiting for you to confirm it. Nothing is saved until you accept.";
        ReplyWith("I added the contact section. WaitingForUserConfirmation");
        _pendingActions.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()).Returns(new System.Collections.Generic.List<CmsPendingActionDto>());
        var conversation = Create();
        conversation.WaitingConfirmationWarning = warning;

        var ok = await conversation.SendAsync(
            new ChatComposerSendRequest { Body = "add a contact form" },
            new System.Collections.Generic.Dictionary<string, string>(),
            "failed");

        ok.ShouldBeTrue();
        conversation.LatestReply.ShouldBe("I added the contact section. " + warning);
        conversation.LatestReply.ShouldNotContain("WaitingForUserConfirmation");
        conversation.LatestReplyIsNotice.ShouldBeTrue();
    }

    [Fact]
    public async Task Stop_cancels_the_turn_and_discards_the_reply()
    {
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<HooshvareRuntimeResultDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        _runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var token = call.ArgAt<CancellationToken>(1);
                started.TrySetResult(token);
                return release.Task.WaitAsync(token);
            });
        _pendingActions.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()).Returns(new System.Collections.Generic.List<CmsPendingActionDto>());
        var conversation = Create();
        var send = conversation.SendAsync(
            new ChatComposerSendRequest { Body = "write the page" },
            new System.Collections.Generic.Dictionary<string, string>(),
            "failed");

        var token = await started.Task;
        conversation.State.IsWaitingForAiResponse.ShouldBeTrue();
        conversation.Stop();
        token.IsCancellationRequested.ShouldBeTrue();

        var ok = await send;
        release.TrySetResult(new HooshvareRuntimeResultDto { Message = "partial draft" });

        ok.ShouldBeFalse();
        conversation.State.IsWaitingForAiResponse.ShouldBeFalse();
        conversation.LatestReply.ShouldBeNull();
    }

    [Fact]
    public void Writer_pane_binds_stop_only_through_the_shared_composer()
    {
        var pane = ReadSource("src", "SufiChain.SufiPlatform.SufiCMS.Blazor", "Components", "Hooshvare", "CmsHooshvarePane.razor");
        var chat = ReadHooshvarePane();
        pane.ShouldContain("OnStop=\"@StopTurnAsync\"");
        chat.ShouldContain("OnStop=\"@OnStop\"");
        chat.ShouldContain("IsSending=\"@(State.IsSendingMessage || State.IsWaitingForAiResponse)\"");

        var workspace = ReadSource("src", "SufiChain.SufiPlatform.SufiCMS.Blazor", "Components", "Editor", "CmsEditorWorkspace.razor");
        var workspaceCode = ReadSource("src", "SufiChain.SufiPlatform.SufiCMS.Blazor", "Components", "Editor", "CmsEditorWorkspace.razor.cs");
        var bubble = ReadHooshvareFile("Components", "HooshvareEditorBubble.razor");
        workspace.ShouldContain("OnStop=\"@StopTurnAsync\"");
        workspaceCode.ShouldContain("Conversation?.Stop(L[\"CmsHooshvare:Stopped\"].Value)");
        bubble.ShouldContain("OnStop=\"@OnStop\"");
    }

    private static string ReadHooshvareFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(
                new[]
                {
                    dir.FullName,
                    "modules",
                    "ai-hooshvare",
                    "src",
                    "SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public"
                }.Concat(parts).ToArray());
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join("/", parts));
    }

    private static string ReadSource(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join("/", parts));
    }

    private static string ReadHooshvarePane()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(
                dir.FullName,
                "modules",
                "ai-hooshvare",
                "src",
                "SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public",
                "Components",
                "HooshvareChatPane.razor");
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("HooshvareChatPane.razor");
    }
}
