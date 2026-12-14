using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;

/// <summary>
/// Document area with a CMS Hooshvare prompt bubble on top. Chat history opens in a drawer, including
/// pending-action confirmation cards, and opens automatically when a turn proposes actions.
/// </summary>
public partial class CmsEditorWorkspace : CMSComponentBase, IDisposable
{
    private const string EditorModulePath = "./_content/SufiChain.SufiPlatform.SufiCMS.Blazor/cms-editor.js";

    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private CmsStyleReviewSession ChangeReview { get; set; } = default!;
    [Parameter, EditorRequired] public CmsHooshvareConversation? Conversation { get; set; }
    [Parameter] public string Title { get; set; } = string.Empty;
    [Parameter] public string? Placeholder { get; set; }
    [Parameter] public IReadOnlyList<string> ShortcutPrompts { get; set; } = Array.Empty<string>();
    /// <summary>
    /// Lets the host handle a shortcut chip itself (for example Translate opens the language dialog so the turn carries
    /// a target language). Return true when handled; otherwise the chip text is sent as a prompt.
    /// </summary>
    [Parameter] public Func<string, Task<bool>>? ShortcutHandler { get; set; }
    /// <summary>Builds the turn context; the host may also flush pending edits here so the Hooshvare reads the latest draft.</summary>
    [Parameter] public Func<Task<IDictionary<string, string>>>? ContextProvider { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
    /// <summary>Hooshvare type switch, rendered above the bubble's thinking row and composer.</summary>
    [Parameter] public RenderFragment? BubbleHeader { get; set; }
    [Parameter] public RenderFragment? ComposerToolbar { get; set; }
    [Parameter] public EventCallback OnTurnCompleted { get; set; }
    [Parameter] public bool Enabled { get; set; } = true;
    [Parameter] public string PinStorageKey { get; set; } = "sufi-cms-editor-rail-pinned";
    [Parameter] public string? Class { get; set; }

    private Guid? _modelConfigurationId;
    private bool _unavailable;
    private CmsHooshvareConversation? _initAttempt;
    private bool _historyOpen;
    private CmsHooshvareConversation? _replySubscription;

    public bool IsHistoryOpen => _historyOpen;

    private IJSObjectReference? _editorModule;

    private bool IsAvailable => Enabled && !_unavailable && Conversation != null;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        ChangeReview.ChangeRequested += FocusComposerAsync;
    }

    private bool _dockOpen;

    private string ShellClass =>
        $"cms-workspace cms-workspace--with-hooshvare {(_dockOpen ? "cms-workspace--dock-open" : "")} {Class}";

    private void ToggleDock() => _dockOpen = !_dockOpen;

    protected override async Task OnParametersSetAsync()
    {
        if (Conversation == null)
        {
            return;
        }

        SubscribeToReplies(Conversation);
        Conversation.SectionReferenceFormat = L["CmsHooshvare:SectionReference"];
        Conversation.SectionReferenceFallback = L["CmsHooshvare:SectionReferenceFallback"];
        Conversation.WaitingConfirmationWarning = L["CmsHooshvare:WaitingForUserConfirmation"];

        if (Conversation.IsInitialized)
        {
            _unavailable = false;
            return;
        }

        if (ReferenceEquals(_initAttempt, Conversation))
        {
            return;
        }

        _initAttempt = Conversation;

        try
        {
            await Conversation.InitializeAsync();
            _unavailable = false;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "CMS Hooshvare {HooshvareKey} is not available.", Conversation.HooshvareKey);
            _unavailable = true;
        }
    }

    /// <summary>Sends a prompt on the user's behalf (shortcut chips, "Ask AI" on a section, Translate).</summary>
    public async Task SendPromptAsync(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt) || !IsAvailable || Conversation!.State.IsWaitingForAiResponse)
        {
            return;
        }

        await SendAsync(new ChatComposerSendRequest { Body = prompt });
    }

    public void OpenConversation()
    {
        _historyOpen = true;
        StateHasChanged();
    }

    /// <summary>Opens or closes the chat-history drawer.</summary>
    public void ToggleHistory()
    {
        _historyOpen = !_historyOpen;
        StateHasChanged();
    }

    private Task StopTurnAsync()
    {
        Conversation?.Stop(L["CmsHooshvare:Stopped"].Value);
        return Task.CompletedTask;
    }

    private async Task SendAsync(ChatComposerSendRequest request)
    {
        if (Conversation == null)
        {
            return;
        }

        request.ModelConfigurationId ??= _modelConfigurationId;
        IDictionary<string, string> context = ContextProvider == null ? new Dictionary<string, string>() : await ContextProvider();
        await Conversation.SendAsync(request, context, ex => CmsHooshvareTurnPolicy.TurnFailureText(ex, key => L[key].Value, "CmsHooshvare:ReplyFailed"));

        await OnTurnCompleted.InvokeAsync();
        await InvokeAsync(StateHasChanged);
    }

    private async Task SelectShortcutAsync(string prompt)
    {
        if (ShortcutHandler != null && await ShortcutHandler(prompt))
        {
            return;
        }

        await SendPromptAsync(prompt);
    }

    /// <summary>The docked panel shows the conversation's latest reply (#340: it used to appear only in the drawer).</summary>
    private string? ReplyPreview => Conversation?.LatestReply;

    private void DismissReplyPreview() => Conversation?.DismissLatestReply();

    private void SubscribeToReplies(CmsHooshvareConversation conversation)
    {
        if (ReferenceEquals(_replySubscription, conversation))
        {
            return;
        }

        if (_replySubscription != null)
        {
            _replySubscription.ReplyReceived -= OnReplyReceived;
        }

        _replySubscription = conversation;
        _replySubscription.ReplyReceived += OnReplyReceived;
    }

    private void OnReplyReceived()
    {
        _ = InvokeAsync(() =>
        {
            if (_replySubscription?.LatestReplyHasActions == true)
            {
                _historyOpen = true;
            }

            StateHasChanged();
        });
    }

    private void OnHistoryOpenChanged(bool open) => _historyOpen = open;

    private void OnModelConfigurationIdChanged(Guid? id) => _modelConfigurationId = id;

    public void Dispose()
    {
        ChangeReview.ChangeRequested -= FocusComposerAsync;
        if (_replySubscription != null)
        {
            _replySubscription.ReplyReceived -= OnReplyReceived;
            _replySubscription = null;
        }
    }

    private async Task FocusComposerAsync()
    {
        try
        {
            _editorModule ??= await JS.InvokeAsync<IJSObjectReference>("import", EditorModulePath);
            await _editorModule.InvokeVoidAsync("focusComposer");
        }
        catch (Exception exception) when (exception is JSDisconnectedException or InvalidOperationException)
        {
        }
    }

    private async Task OnMessagesCleared()
    {
        if (Conversation != null)
        {
            await Conversation.ResetAsync();
        }
    }
}
