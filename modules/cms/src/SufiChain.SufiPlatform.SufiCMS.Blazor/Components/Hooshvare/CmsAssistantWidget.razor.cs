using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

/// <summary>
/// Corner circle Hooshvare for CMS admin pages that are not a document editor (site settings, SEO, analytics,
/// engagement, onboarding). The owning page adds surface-specific context; confirmed actions are reported back
/// so it can reload.
/// </summary>
public partial class CmsAssistantWidget : CMSComponentBase, IDisposable
{
    private const string EditorModulePath = "./_content/SufiChain.SufiPlatform.SufiCMS.Blazor/cms-editor.js";

    [Inject] protected CmsHooshvareConversationFactory ConversationFactory { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private CmsStyleReviewSession ChangeReview { get; set; } = default!;

    [Parameter] public bool Open { get; set; }
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }
    [Parameter, EditorRequired] public string HooshvareKey { get; set; } = SufiCMSHooshvareKeys.SiteOps;
    [Parameter, EditorRequired] public string Surface { get; set; } = string.Empty;
    [Parameter] public string? Title { get; set; }
    [Parameter] public string? EmptyText { get; set; }
    [Parameter] public string[] ShortcutIds { get; set; } = [];
    [Parameter] public Func<IDictionary<string, string>>? ContextProvider { get; set; }
    [Parameter] public EventCallback<CmsPendingActionDto> OnActionResolved { get; set; }

    private CmsHooshvarePane? _pane;
    private CmsHooshvareConversation? _conversation;
    private IJSObjectReference? _editorModule;
    private bool _focusComposer;
    private int _focusAttempts;
    private IDisposable? _globalLauncher;

    protected IReadOnlyList<string> Shortcuts => CmsHooshvareShortcuts.For(HooshvareKey, L, ShortcutIds);

    protected override void OnInitialized()
    {
        _globalLauncher = AiLauncherSuppression.Begin(ScopedServices);
        _conversation = ConversationFactory.Create(HooshvareKey);
        _conversation.ActionResolved += OnConversationActionResolvedAsync;
        ChangeReview.ChangeRequested += OnChangeRequestedAsync;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (!_focusComposer || !Open)
        {
            return;
        }

        try
        {
            _editorModule ??= await JS.InvokeAsync<IJSObjectReference>("import", EditorModulePath);
            if (await _editorModule.InvokeAsync<bool>("focusComposer") || _focusAttempts >= 5)
            {
                _focusComposer = false;
                return;
            }

            _focusAttempts++;
            await InvokeAsync(StateHasChanged);
        }
        catch (Exception exception) when (exception is JSDisconnectedException or InvalidOperationException)
        {
            _focusComposer = false;
        }
    }

    private async Task OnChangeRequestedAsync()
    {
        _focusAttempts = 0;
        _focusComposer = true;
        if (!Open)
        {
            await InvokeAsync(() => SetOpenAsync(true));
        }

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>Opens the circle widget and sends a prompt on the user's behalf.</summary>
    public async Task AskAsync(string prompt)
    {
        if (!Open)
        {
            await SetOpenAsync(true);
        }

        await InvokeAsync(StateHasChanged);
        for (var attempt = 0; _pane == null && attempt < 8; attempt++)
        {
            await Task.Yield();
        }

        if (_pane != null)
        {
            await _pane.SendPromptAsync(prompt);
        }
    }

    private IDictionary<string, string> BuildContext()
    {
        var context = ContextProvider?.Invoke() ?? new Dictionary<string, string>();
        context[SufiCMSHooshvareKeys.Context.Surface] = Surface;
        return context;
    }

    private async Task SetOpenAsync(bool open)
    {
        Open = open;
        await OpenChanged.InvokeAsync(open);
    }

    private Task OnConversationActionResolvedAsync(CmsPendingActionDto action) =>
        InvokeAsync(() => OnActionResolved.InvokeAsync(action));

    public void Dispose()
    {
        _globalLauncher?.Dispose();
        ChangeReview.ChangeRequested -= OnChangeRequestedAsync;
        if (_conversation != null)
        {
            _conversation.ActionResolved -= OnConversationActionResolvedAsync;
        }
    }
}
