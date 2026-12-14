using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

/// <summary>
/// Chat pane for a CMS Hooshvare. The owning page supplies the current context (surface, page, selection) per
/// turn; proposed actions appear in the timeline as confirmation cards.
/// </summary>
public partial class CmsHooshvarePane : CMSComponentBase, IDisposable
{
    [Parameter, EditorRequired] public CmsHooshvareConversation? Conversation { get; set; }
    [Parameter] public string? Title { get; set; }
    [Parameter] public string? EmptyText { get; set; }
    [Parameter] public IReadOnlyList<string> ShortcutPrompts { get; set; } = Array.Empty<string>();
    [Parameter] public EventCallback<string> OnShortcutSelected { get; set; }
    [Parameter] public Func<IDictionary<string, string>>? ContextProvider { get; set; }
    [Parameter] public string? Class { get; set; }

    private Guid? _modelConfigurationId;
    private bool _unavailable;
    private CmsHooshvareConversation? _initAttempt;
    private Guid? _initPageId;

    protected override async Task OnParametersSetAsync()
    {
        if (Conversation == null)
        {
            return;
        }

        Conversation.WaitingConfirmationWarning = L["CmsHooshvare:WaitingForUserConfirmation"];
        if (Conversation.IsInitialized)
        {
            _unavailable = false;
            return;
        }

        if (ReferenceEquals(_initAttempt, Conversation) && _initPageId == Conversation.PageId)
        {
            return;
        }

        _initAttempt = Conversation;
        _initPageId = Conversation.PageId;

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

    /// <summary>Sends a prompt on the user's behalf, e.g. from a shortcut chip or a section's "Ask AI" action.</summary>
    public async Task SendPromptAsync(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt) || Conversation == null || Conversation.State.IsWaitingForAiResponse)
        {
            return;
        }

        await SendAsync(new ChatComposerSendRequest { Body = prompt });
        await InvokeAsync(StateHasChanged);
    }

    private Task SelectShortcutAsync(string prompt) =>
        OnShortcutSelected.HasDelegate ? OnShortcutSelected.InvokeAsync(prompt) : SendPromptAsync(prompt);

    private Task StopTurnAsync()
    {
        Conversation?.Stop(L["CmsHooshvare:Stopped"].Value);
        return Task.CompletedTask;
    }

    public void Dispose() => Conversation?.Dispose();

    private async Task SendAsync(ChatComposerSendRequest request)
    {
        if (Conversation == null)
        {
            return;
        }

        request.ModelConfigurationId ??= _modelConfigurationId;
        var context = ContextProvider?.Invoke() ?? new Dictionary<string, string>();
        await Conversation.SendAsync(request, context, ex => CmsHooshvareTurnPolicy.TurnFailureText(ex, key => L[key].Value, "CmsHooshvare:ReplyFailed"));
    }

    private void OnModelConfigurationIdChanged(Guid? id) => _modelConfigurationId = id;

    private Task OnMessagesCleared() => Conversation?.ResetAsync() ?? Task.CompletedTask;
}
