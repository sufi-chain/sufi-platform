using System.Globalization;

using Microsoft.AspNetCore.Components;

using Microsoft.Extensions.Logging;

using SufiChain.SufiBlazor.Components;

using SufiChain.SufiBlazor.Components.Actions;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;



public partial class HooshvareContextUsagePanel : AIHooshvarePublicComponentBase

{

    [Inject]

    private ILogger<HooshvareContextUsagePanel> ComponentLogger { get; set; } = default!;



    [Inject]

    private IHooshvareContextUsageAppService ContextUsageAppService { get; set; } = default!;



    [Inject]

    private IChatMessageAppService ChatMessageAppService { get; set; } = default!;



    [Parameter]

    public HooshvareContextUsageDto? Usage { get; set; }



    /// <summary>

    /// Dense layout for composer popovers (Cursor-style context usage card).

    /// </summary>

    [Parameter]

    public bool Compact { get; set; }



    [Parameter]

    public bool ShowCloseButton { get; set; }



    [Parameter]

    public bool ShowActions { get; set; } = true;



    [Parameter]

    public EventCallback OnClose { get; set; }



    [Parameter]

    public EventCallback<HooshvareContextUsageDto?> UsageChanged { get; set; }



    /// <summary>

    /// Raised after chat messages for the session were soft-deleted.

    /// Hosts should refresh the transcript/timeline.

    /// </summary>

    [Parameter]

    public EventCallback MessagesCleared { get; set; }



    [Parameter]

    public bool ShowTurns { get; set; } = true;



    private bool _isBusy;

    private string? _busyAction;

    private IReadOnlyList<HooshvareContextTurnDto> _turns = Array.Empty<HooshvareContextTurnDto>();

    private Guid? _loadedTurnsSessionId;



    protected override async Task OnParametersSetAsync()

    {

        await LoadTurnsIfNeededAsync();

    }



    private async Task LoadTurnsIfNeededAsync()

    {

        if (!ShowTurns || Compact || Usage?.SessionId is not Guid sessionId || sessionId == Guid.Empty)

        {

            _turns = Array.Empty<HooshvareContextTurnDto>();

            _loadedTurnsSessionId = null;

            return;

        }



        if (_loadedTurnsSessionId == sessionId)

        {

            return;

        }



        try

        {

            _turns = await ContextUsageAppService.GetTurnsAsync(sessionId);

            _loadedTurnsSessionId = sessionId;

        }

        catch (Exception ex)

        {

            ComponentLogger.LogWarning(ex, "Hooshvare context turns failed to load. SessionId={SessionId}", sessionId);

            _turns = Array.Empty<HooshvareContextTurnDto>();

        }

    }



    private string CssClass => Compact

        ? "hooshvare-context-usage-panel hooshvare-context-usage-panel--compact"

        : "hooshvare-context-usage-panel";



    private string PercentLabel =>

        string.Format(CultureInfo.CurrentCulture, L["Hooshvare:ContextFullPercent"], FormatPercent(Usage?.UsedPercent ?? 0));



    private string TokensLabel =>

        string.Format(

            CultureInfo.CurrentCulture,

            L["Hooshvare:ContextTokensSummary"],

            FormatTokenCount(Usage?.UsedTokens ?? 0),

            FormatTokenCount(Usage?.MaxContextTokens ?? 0));



    private int MaxContextTokens =>

        Usage is { MaxContextTokens: > 0 } ? Usage.MaxContextTokens : 200000;



    private int FreeCapacityTokens =>

        Math.Max(0, MaxContextTokens - (Usage?.UsedTokens ?? 0));



    private bool CanAct =>

        ShowActions &&

        !_isBusy &&

        Usage?.SessionId is Guid sessionId &&

        sessionId != Guid.Empty;



    private bool CanSummarize =>

        CanAct &&

        (Usage!.UsedTokens > 0 || Usage.Segments.Count > 0);



    private bool CanReset => CanSummarize;



    private bool IsSummarizing => _busyAction == "summarize";



    private bool IsResetting => _busyAction == "reset";



    private bool IsClearingMessages => _busyAction == "clear-messages";



    private bool CanClearMessages => CanAct;



    private SbButtonVariant SummarizeVariant =>

        Usage?.SummarizationRecommended == true || Usage?.SummarizationRequired == true

            ? SbButtonVariant.Solid

            : SbButtonVariant.Outline;



    private SbColor SummarizeColor =>

        Usage?.SummarizationRequired == true

            ? SbColor.Danger

            : Usage?.SummarizationRecommended == true

                ? SbColor.Warning

                : SbColor.Primary;



    private IReadOnlyList<HooshvareContextSegmentUsageDto> VisibleSegments =>

        Usage?.Segments.Where(segment => segment.EstimatedTokens > 0).ToList()

        ?? (IReadOnlyList<HooshvareContextSegmentUsageDto>)Array.Empty<HooshvareContextSegmentUsageDto>();



    private static string FormatPercent(decimal percent) =>

        percent.ToString(percent >= 10 ? "0" : "0.#", CultureInfo.CurrentCulture);



    private static string FormatTokenCount(int tokens)

    {

        if (tokens >= 1_000_000)

        {

            return (tokens / 1_000_000m).ToString("0.#", CultureInfo.CurrentCulture) + "M";

        }



        if (tokens >= 1_000)

        {

            return (tokens / 1_000m).ToString("0.#", CultureInfo.CurrentCulture) + "K";

        }



        return tokens.ToString("N0", CultureInfo.CurrentCulture);

    }



    private string GetSegmentDisplayName(HooshvareContextSegmentUsageDto segment)

    {

        var key = $"Hooshvare:ContextSegment:{segment.Key}";

        var localized = L[key];

        return localized.ResourceNotFound || string.Equals(localized.Value, key, StringComparison.Ordinal)

            ? (string.IsNullOrWhiteSpace(segment.DisplayName) ? segment.Key : segment.DisplayName)

            : localized.Value;

    }



    private static string GetSegmentModifier(string key) => key switch

    {

        HooshvareContextSegmentKeys.SystemPrompt => "system",

        HooshvareContextSegmentKeys.Summary => "summary",

        HooshvareContextSegmentKeys.Conversation => "conversation",

        HooshvareContextSegmentKeys.RagKnowledge => "rag",

        HooshvareContextSegmentKeys.McpTools => "mcp",

        HooshvareContextSegmentKeys.DynamicTools => "dynamic",

        HooshvareContextSegmentKeys.Metadata => "metadata",

        _ => "other"

    };



    private string GetSegmentBarStyle(HooshvareContextSegmentUsageDto segment)

    {

        // Fill against max context so 9% used reads as a short bar, not a full bar.

        var width = Math.Clamp(segment.EstimatedTokens * 100d / MaxContextTokens, 0, 100);

        return $"width:{width.ToString("0.###", CultureInfo.InvariantCulture)}%";

    }



    private Task HandleCloseAsync() => OnClose.InvokeAsync();



    private async Task SummarizeAsync()

    {

        if (!CanSummarize || Usage?.SessionId is not Guid sessionId)

        {

            ComponentLogger.LogDebug(

                "Hooshvare context summarize ignored. SessionId={SessionId} CanSummarize={CanSummarize} IsDisposed={IsDisposed}",

                Usage?.SessionId,

                CanSummarize,

                IsDisposed);

            return;

        }



        ComponentLogger.LogInformation("Hooshvare context summarize UI started. SessionId={SessionId}", sessionId);

        _isBusy = true;

        _busyAction = "summarize";

        try

        {

            var session = await ContextUsageAppService.SummarizeSessionAsync(sessionId);

            ComponentLogger.LogDebug(

                "Hooshvare context summarize UI service returned. SessionId={SessionId} UsedTokens={UsedTokens} IsDisposed={IsDisposed}",

                sessionId,

                session.Usage.UsedTokens,

                IsDisposed);

            if (!IsDisposed)

            {

                Usage = session.Usage;

                _loadedTurnsSessionId = null;

                await LoadTurnsIfNeededAsync();

            }



            await UsageChanged.InvokeAsync(session.Usage);



            if (!IsDisposed)

            {

                await Notify.SuccessAsync(L["Hooshvare:ContextSummarized"]);

            }

        }

        catch (Exception ex)

        {

            ComponentLogger.LogError(ex, "Hooshvare context summarize UI failed. SessionId={SessionId} IsDisposed={IsDisposed}", sessionId, IsDisposed);

            await HandleErrorSafeAsync(ex);

        }

        finally

        {

            ResetBusyStateIfAlive();

        }

    }



    private async Task ResetContextAsync()

    {

        if (!CanReset || Usage?.SessionId is not Guid sessionId)

        {

            ComponentLogger.LogDebug(

                "Hooshvare context reset ignored. SessionId={SessionId} CanReset={CanReset} IsDisposed={IsDisposed}",

                Usage?.SessionId,

                CanReset,

                IsDisposed);

            return;

        }



        ComponentLogger.LogInformation("Hooshvare context reset UI started. SessionId={SessionId}", sessionId);

        if (!await Message.ConfirmAsync(L["Hooshvare:ResetContextConfirm"]))

        {

            ComponentLogger.LogDebug("Hooshvare context reset cancelled by user. SessionId={SessionId}", sessionId);

            return;

        }



        _isBusy = true;

        _busyAction = "reset";

        try

        {

            var session = await ContextUsageAppService.ClearSessionContextAsync(sessionId);

            ComponentLogger.LogDebug(

                "Hooshvare context reset UI service returned. SessionId={SessionId} UsedTokens={UsedTokens} IsDisposed={IsDisposed}",

                sessionId,

                session.Usage.UsedTokens,

                IsDisposed);

            if (!IsDisposed)

            {

                Usage = session.Usage;

                _loadedTurnsSessionId = null;

                await LoadTurnsIfNeededAsync();

            }



            await UsageChanged.InvokeAsync(session.Usage);



            if (!IsDisposed)

            {

                await Notify.SuccessAsync(L["Hooshvare:ContextReset"]);

            }

        }

        catch (Exception ex)

        {

            ComponentLogger.LogError(ex, "Hooshvare context reset UI failed. SessionId={SessionId} IsDisposed={IsDisposed}", sessionId, IsDisposed);

            await HandleErrorSafeAsync(ex);

        }

        finally

        {

            ResetBusyStateIfAlive();

        }

    }



    private async Task ClearAllMessagesAsync()

    {

        if (!CanClearMessages || Usage?.SessionId is not Guid sessionId)

        {

            ComponentLogger.LogDebug(

                "Chat/context clear ignored. SessionId={SessionId} CanClearMessages={CanClearMessages} IsDisposed={IsDisposed}",

                Usage?.SessionId,

                CanClearMessages,

                IsDisposed);

            return;

        }



        ComponentLogger.LogInformation("Chat/context clear UI started. SessionId={SessionId}", sessionId);

        if (!await Message.ConfirmAsync(L["Hooshvare:ClearAllMessagesConfirm"]))

        {

            ComponentLogger.LogDebug("Chat/context clear cancelled by user. SessionId={SessionId}", sessionId);

            return;

        }



        _isBusy = true;

        _busyAction = "clear-messages";

        try

        {

            ComponentLogger.LogDebug("Chat/context clear calling chat message service. SessionId={SessionId}", sessionId);

            await ChatMessageAppService.ClearSessionMessagesAsync(sessionId);

            ComponentLogger.LogDebug("Chat/context clear chat message service returned. SessionId={SessionId}", sessionId);



            // Keep AI context accounting aligned with an empty transcript.

            ComponentLogger.LogDebug("Chat/context clear calling context service. SessionId={SessionId}", sessionId);

            var session = await ContextUsageAppService.ClearSessionContextAsync(sessionId);

            ComponentLogger.LogDebug(

                "Chat/context clear context service returned. SessionId={SessionId} UsedTokens={UsedTokens} IsDisposed={IsDisposed}",

                sessionId,

                session.Usage.UsedTokens,

                IsDisposed);



            if (!IsDisposed)

            {

                Usage = session.Usage;

                _loadedTurnsSessionId = null;

                await LoadTurnsIfNeededAsync();

            }



            // Start both parent callbacks before awaiting either one. The first

            // callback can rerender and dispose this panel, but must not prevent

            // the transcript refresh callback from being dispatched.

            var usageChangedTask = UsageChanged.InvokeAsync(session.Usage);

            var messagesClearedTask = MessagesCleared.InvokeAsync();

            await Task.WhenAll(usageChangedTask, messagesClearedTask);

            ComponentLogger.LogInformation("Chat/context clear UI callbacks completed. SessionId={SessionId}", sessionId);



            if (!IsDisposed)

            {

                await Notify.SuccessAsync(L["Hooshvare:MessagesCleared"]);

            }

        }

        catch (Exception ex)

        {

            ComponentLogger.LogError(ex, "Chat/context clear UI failed. SessionId={SessionId} IsDisposed={IsDisposed}", sessionId, IsDisposed);

            await HandleErrorSafeAsync(ex);

        }

        finally

        {

            ResetBusyStateIfAlive();

        }

    }



    private async Task HandleErrorSafeAsync(Exception exception)

    {

        if (IsDisposed)

        {

            ComponentLogger.LogError(exception, "Hooshvare context action failed after component disposal.");

            return;

        }



        try

        {

            await HandleErrorAsync(exception);

        }

        catch (ObjectDisposedException) when (IsDisposed)

        {

            // The component can be disposed while the error is being reported.

            ComponentLogger.LogWarning("Hooshvare context error reporting raced with component disposal.");

        }

    }



    private void ResetBusyStateIfAlive()

    {

        if (!IsDisposed)

        {

            _isBusy = false;

            _busyAction = null;

        }

    }

}

