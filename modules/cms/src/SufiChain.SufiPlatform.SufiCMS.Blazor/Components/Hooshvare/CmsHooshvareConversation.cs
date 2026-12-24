using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

/// <summary>
/// One CMS Hooshvare conversation (SiteBuilder, Writer or SiteOps) shown in a rail or pane.
/// Proposal tools create pending actions on the session; after each turn the new ones are attached to the
/// assistant message so the timeline renders them as confirmation cards. Results of confirmed actions are sent
/// back to the Hooshvare in the next turn's metadata.
/// </summary>
public class CmsHooshvareConversation : IDisposable
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> EntityLocks = new();
    private readonly IHooshvareRuntimeAppService? _runtime;
    private readonly ISufiCMSHooshvareResolver _resolver;
    private readonly IHooshvareCatalogAppService? _catalog;
    private readonly IChatComposerCapabilitiesAppService _composerCapabilities;
    private readonly IChatSessionAppService _sessions;
    private readonly ICmsPendingActionAppService _pendingActions;
    private readonly IChatHubClientService _progressHub;
    private readonly ILogger _logger;
    private readonly Dictionary<Guid, List<Guid>> _actionsByMessage = new();
    private readonly HashSet<Guid> _knownActionIds = new();
    private const int LastActionResultMaxLength = 4000;
    private readonly List<ActionResultMemory> _actionResults = new();
    private CancellationTokenSource? _turnCancellation;

    private readonly IChatMessageAppService? _messages;

    public CmsHooshvareConversation(
        IHooshvareRuntimeAppService? runtime,
        ISufiCMSHooshvareResolver resolver,
        IHooshvareCatalogAppService? catalog,
        IChatComposerCapabilitiesAppService composerCapabilities,
        IChatSessionAppService sessions,
        ICmsPendingActionAppService pendingActions,
        IChatHubClientService progressHub,
        ILogger logger,
        string hooshvareKey,
        IChatMessageAppService? messages = null)
    {
        _runtime = runtime;
        _resolver = resolver;
        _catalog = catalog;
        _composerCapabilities = composerCapabilities;
        _sessions = sessions;
        _pendingActions = pendingActions;
        _progressHub = progressHub;
        _logger = logger;
        HooshvareKey = hooshvareKey;
        _messages = messages;
    }

    public string HooshvareKey { get; }
    public ChatMessengerState State { get; } = new();
    public Guid HooshvareId { get; private set; }
    public Guid WorkspaceId { get; private set; }
    public bool AllowUserModelSelection { get; private set; }
    public bool AllowComposerEmoji { get; private set; } = true;
    public bool AllowComposerAudio { get; private set; }
    public bool AllowComposerAttachment { get; private set; }
    public bool AllowComposerContext { get; private set; }

    public string? HooshvareDisplayName { get; private set; }
    public bool IsInitialized { get; private set; }
    public Guid? SessionId { get; private set; }

    /// <summary>Editor page this conversation belongs to. Null only for a host that has not bound a page.</summary>
    public Guid? PageId { get; private set; }

    public const string SessionPageIdKey = "cms.pageId";
    public HooshvareContextUsageDto? ContextUsage { get; private set; }
    public Guid? CurrentUserId { get; set; }

    /// <summary>
    /// Runs each turn in its own DI scope so it survives the circuit (sufi-chain#340 B1). Null falls back to the
    /// injected runtime (tests and hosts without a root provider).
    /// </summary>
    public ICmsHooshvareTurnRunner? TurnRunner { get; set; }

    /// <summary>Localized "the «{0}» section" used when a reply names a section by its internal id.</summary>
    public string SectionReferenceFormat { get; set; } = "the \"{0}\" section";

    /// <summary>Localized "this section" used when the id's heading is unknown.</summary>
    public string SectionReferenceFallback { get; set; } = "this section";

    /// <summary>
    /// Localized warning that replaces the raw WaitingForUserConfirmation status when the model copies it into a reply.
    /// </summary>
    public string WaitingConfirmationWarning { get; set; } =
        "This change is waiting for you to confirm it. Nothing is saved until you accept.";

    /// <summary>Page created or filled by cms.save_page_draft during the latest turn.</summary>
    public Guid? CreatedPageId { get; private set; }

    /// <summary>
    /// Links pending actions created during this conversation's turns (see <see cref="CmsHooshvareTurnScope"/>).
    /// sufi-chain#340: this is the chat <see cref="SessionId"/> once the session exists, so a proposal row and its chat
    /// share one id. The random id is only a fallback for when the session could not be created.
    /// </summary>
    public Guid ConversationId => SessionId ?? _fallbackConversationId;

    private Guid _fallbackConversationId = Guid.NewGuid();

    /// <summary>
    /// Latest assistant reply of this conversation, shown in the docked panel until the user dismisses it or sends again.
    /// Set the moment the reply arrives, so the panel does not depend on the rest of the turn finishing (#340).
    /// </summary>
    public string? LatestReply { get; private set; }

    /// <summary>True when the latest reply carries pending-action cards (shown in the history drawer).</summary>
    public bool LatestReplyHasActions { get; private set; }

    /// <summary>
    /// True when <see cref="LatestReply"/> is a failure notice rather than a model reply (#340). The notice is
    /// ephemeral: the timeline filters it out, so the panel must not quote it as a reply, feed it back to the
    /// model, or let a later real reply of the same turn replace it silently.
    /// </summary>
    public bool LatestReplyIsNotice { get; private set; }

    /// <summary>Raised when an assistant reply is added; hosts re-render the docked panel.</summary>
    public event Action? ReplyReceived;

    public void DismissLatestReply()
    {
        LatestReply = null;
        LatestReplyHasActions = false;
        LatestReplyIsNotice = false;
    }

    /// <summary>
    /// Drop one discarded proposal and the "still waiting" banner in this same call.
    /// The editor does not remount to clear them.
    /// </summary>
    public void ClearDiscardedProposal(Guid actionId)
    {
        var removed = false;
        foreach (var messageId in _actionsByMessage.Keys.ToList())
        {
            var ids = _actionsByMessage[messageId];
            if (!ids.Contains(actionId))
            {
                continue;
            }

            removed = true;
            ids.Remove(actionId);
            if (ids.Count == 0)
            {
                _actionsByMessage.Remove(messageId);
            }
        }

        _knownActionIds.Remove(actionId);
        if (removed && _actionsByMessage.Count == 0)
        {
            DismissLatestReply();
        }

        State.NotifyStateChanged();
        ReplyReceived?.Invoke();
    }

    /// <summary>Raised after an action card resolves so the page can reload the affected draft.</summary>
    public event Func<CmsPendingActionDto, Task>? ActionResolved;

    /// <summary>
    /// Keeps history, the open session, and pending cards on this page.
    /// Switching pages drops the previous transcript so another page cannot be restored here.
    /// </summary>
    public void BindPage(Guid pageId)
    {
        if (PageId == pageId)
        {
            return;
        }

        var switching = PageId.HasValue || IsInitialized;
        PageId = pageId;
        if (!switching)
        {
            return;
        }

        Reset();
        IsInitialized = false;
    }

    /// <summary>A card with a page id is shown only on that page. Site-level cards stay.</summary>
    public static bool ShowsOnEditorPage(Guid? actionPageId, Guid? editorPageId) =>
        editorPageId == null || actionPageId == null || actionPageId == editorPageId;

    public async Task InitializeAsync()
    {
        if (IsInitialized)
        {
            return;
        }

        if (_runtime == null || _catalog == null)
        {
            IsInitialized = true;
            return;
        }

        if (HooshvareId == Guid.Empty)
        {
            HooshvareId = await _resolver.ResolveRuntimeIdAsync(HooshvareKey);
        }

        if (HooshvareId == Guid.Empty)
        {
            IsInitialized = true;
            return;
        }

        var catalog = await _catalog.GetAsync(HooshvareId);
        WorkspaceId = catalog.WorkspaceId;
        AllowUserModelSelection = catalog.AllowUserModelSelection;
        AllowComposerEmoji = catalog.AllowComposerEmoji;
        AllowComposerAudio = catalog.AllowComposerAudio;
        AllowComposerAttachment = catalog.AllowComposerAttachment;
        AllowComposerContext = catalog.AllowComposerContext;
        HooshvareDisplayName = catalog.DisplayName;
        await RestorePersistedTranscriptAsync();
        await ApplyComposerCapabilitiesAsync();
        IsInitialized = true;
    }

    private string? _stopNotice;

    /// <summary>Cancels the in-flight Writer turn. A late result is discarded and nothing is applied to the document.</summary>
    public void Stop(string? notice = null)
    {
        if (!string.IsNullOrWhiteSpace(notice))
        {
            _stopNotice = notice;
        }

        _turnCancellation?.Cancel();
    }

    private void FinishStoppedTurn()
    {
        var notice = _stopNotice;
        _stopNotice = null;
        if (!string.IsNullOrWhiteSpace(notice))
        {
            State.FailAiResponse(notice, SessionId);
            return;
        }

        State.IsWaitingForAiResponse = false;
        State.NotifyStateChanged();
    }

    public void Dispose()
    {
        _turnCancellation?.Cancel();
        _turnCancellation?.Dispose();
        _turnCancellation = null;
    }

    private void ReplaceTurnCancellation()
    {
        _turnCancellation?.Dispose();
        _turnCancellation = new CancellationTokenSource();
    }

    /// <summary>Sends the user's message with the page context. Returns false when the turn failed.</summary>
    public Task<bool> SendAsync(ChatComposerSendRequest request, IDictionary<string, string> context, string failureText) =>
        SendAsync(request, context, _ => failureText);

    /// <summary>Sends the user's message. <paramref name="describeFailure"/> sees the exception so a provider status can replace the generic reply.</summary>
    public async Task<bool> SendAsync(ChatComposerSendRequest request, IDictionary<string, string> context, Func<Exception, string> describeFailure)
    {
        if (string.IsNullOrWhiteSpace(request.Body) && request.AttachmentFileIds.Count == 0)
        {
            return false;
        }

        _stopNotice = null;
        await InitializeAsync();
        // sufi-chain#340: open the chat session before the turn, so proposals are stored under the chat SessionId.
        await EnsureComposerSessionAsync(force: true, context);
        // The proposals of this turn carry this id even if the runtime answers with another session.
        var turnConversationId = ConversationId;
        CreatedPageId = null;
        DismissLatestReply();

        var history = BuildConversationHistory();
        AddMessage(request.Body, ChatMessageSenderKind.Operator);
        State.ClearDraft();
        State.ClearAiProgress();
        State.IsWaitingForAiResponse = true;
        State.NotifyStateChanged();
        ReplaceTurnCancellation();
        var turnCancellation = _turnCancellation!.Token;

        var metadata = new Dictionary<string, string>(context, StringComparer.Ordinal);
        if (_actionResults.Count > 0)
        {
            metadata[SufiCMSHooshvareKeys.Context.LastActionResult] = SerializeActionResults(_actionResults);
        }

        // The runtime emits MCP progress only for a joined turn. Without this, the
        // editor bubble stays on the generic thinking label for the whole request.
        var progress = await StartProgressAsync();
        try
        {
            HooshvareRuntimeResultDto result;
            try
            {
                var turn = new CmsHooshvareTurnContext
                {
                    ConversationId = turnConversationId,
                    HooshvareKey = HooshvareKey,
                    PageId = metadata.TryGetValue(SufiCMSHooshvareKeys.Context.PageId, out var pageId) && Guid.TryParse(pageId, out var parsedPageId)
                        ? parsedPageId
                        : null,
                    PageKind = metadata.TryGetValue(SufiCMSHooshvareKeys.Context.PageKind, out var pageKind) ? pageKind : null,
                    IsSectionTemplate = metadata.TryGetValue(SufiCMSHooshvareKeys.Context.IsSectionTemplate, out var sectionTemplate)
                        && bool.TryParse(sectionTemplate, out var isSectionTemplate)
                        && isSectionTemplate,
                    Culture = metadata.TryGetValue(SufiCMSHooshvareKeys.Context.Culture, out var culture) ? culture : null,
                    SelectedSectionId = metadata.TryGetValue(SufiCMSHooshvareKeys.Context.SelectedSectionId, out var sectionId)
                        ? sectionId
                        : null
                };
                using var scope = CmsHooshvareTurnScope.Begin(turn);
                try
                {
                var runtimeRequest = new HooshvareRuntimeRequestDto
                {
                    HooshvareId = HooshvareId,
                    Message = request.Body,
                    ConversationHistory = history,
                    SessionId = SessionId,
                    PersistChatSession = true,
                    AttachmentFileIds = request.AttachmentFileIds.ToList(),
                    ModelConfigurationId = CmsHooshvareTurnPolicy.ModelConfigurationIdToSend(AllowUserModelSelection, request.ModelConfigurationId),
                    ReasoningEffort = request.ReasoningEffort,
                    MetadataJson = HooshvareRequestContextMetadata.BuildJson(metadata),
                    ProgressTurnId = progress?.TurnId
                };
                if (_runtime == null && TurnRunner == null)
                {
                    throw new InvalidOperationException("CMS Hooshvare runtime is not available.");
                }

                result = TurnRunner != null
                    ? await TurnRunner.SendAsync(runtimeRequest, turnCancellation)
                    : await _runtime!.SendAsync(runtimeRequest, turnCancellation);
                }
                finally
                {
                    CreatedPageId = turn.CreatedPageId;
                }
            }
            catch (Exception ex)
            {
                if (ex is OperationCanceledException || turnCancellation.IsCancellationRequested)
                {
                    FinishStoppedTurn();
                    return false;
                }

                if (CmsHooshvareTurnPolicy.TryDescribeBusinessError(ex, out var errorCode, out var errorData))
                {
                    _logger.LogError(ex, "CMS Hooshvare {HooshvareKey} turn failed. SessionId={SessionId} Code={ErrorCode} Data={ErrorData}", HooshvareKey, SessionId, errorCode, errorData);
                }
                else
                {
                    _logger.LogError(ex, "CMS Hooshvare {HooshvareKey} turn failed. SessionId={SessionId}", HooshvareKey, SessionId);
                }
                var failureText = CmsHooshvareReplyText.Present(describeFailure(ex), WaitingConfirmationWarning).Text;
                if (string.IsNullOrWhiteSpace(failureText))
                {
                    failureText = string.IsNullOrWhiteSpace(WaitingConfirmationWarning)
                        ? "WorkspaceChat:ReplyFailed"
                        : WaitingConfirmationWarning.Trim();
                }

                // Publish the docked text before any notify. A notify while waiting is still true
                // hides the preview, and the next render can leave the bubble empty.
                LatestReply = failureText;
                LatestReplyHasActions = false;
                LatestReplyIsNotice = true;
                State.IsWaitingForAiResponse = false;
                State.FailAiResponse(failureText, SessionId);
                ReplyReceived?.Invoke();
                return false;
            }

            if (turnCancellation.IsCancellationRequested)
            {
                FinishStoppedTurn();
                return false;
            }

            _actionResults.Clear();
            SessionId = result.SessionId ?? SessionId;
            if (SessionId.HasValue)
            {
                State.SelectSession(SessionId.Value);
            }

            if (HasVisibleContextUsage(result.ContextUsage))
            {
                ContextUsage = result.ContextUsage;
            }

            var reply = CmsHooshvareReplyText.ReplaceSectionIds(
                result.Message,
                ReadSectionHeadings(metadata),
                SectionReferenceFormat,
                SectionReferenceFallback);
            var presented = CmsHooshvareReplyText.Present(reply, WaitingConfirmationWarning);
            reply = presented.Text;
            // CMSAI-02: publish docked preview + clear waiting before AddMessage / AttachNewActionsAsync
            // (same ordering as the failure path). A slow card lookup must not leave the bubble empty.
            LatestReply = string.IsNullOrWhiteSpace(reply) ? null : reply;
            LatestReplyHasActions = false;
            LatestReplyIsNotice = presented.IsNotice;
            State.IsWaitingForAiResponse = false;
            ReplyReceived?.Invoke();
            if (string.IsNullOrWhiteSpace(reply))
            {
                State.NotifyStateChanged();
                return true;
            }

            var messageId = AddMessage(reply, ChatMessageSenderKind.Assistant);
            try
            {
                await AttachNewActionsAsync(messageId, turnConversationId);
            }
            catch (Exception ex)
            {
                // The reply already arrived; a failed card lookup must not hide it or leave the panel waiting.
                _logger.LogWarning(ex, "CMS Hooshvare {HooshvareKey} pending actions could not be attached. SessionId={SessionId}", HooshvareKey, SessionId);
            }

            LatestReplyHasActions = _actionsByMessage.ContainsKey(messageId);
            State.NotifyStateChanged();
            return true;
        }
        finally
        {
            if (State.IsWaitingForAiResponse)
            {
                State.IsWaitingForAiResponse = false;
                State.NotifyStateChanged();
            }

            await StopProgressAsync(progress);
        }
    }

    /// <summary>
    /// sufi-chain#340: a page reload mid-turn loses the chat, which lives only in this page's memory, but the turn's
    /// proposals are still pending in the database. Shows this user's open proposals for the page as one assistant
    /// message with confirmation cards, so they can still be accepted or rejected. Returns how many were shown.
    /// </summary>
    public async Task<int> RestorePendingActionsAsync(Guid pageId, string restoredText)
    {
        var actions = await _pendingActions.GetListAsync(new GetCmsPendingActionsInput
        {
            PageId = pageId,
            Status = CmsPendingActionStatus.Pending
        });
        var open = actions
            .Where(action => action.PageId == pageId && action.Status == CmsPendingActionStatus.Pending)
            .Where(action => ShowsOnEditorPage(action.PageId, PageId ?? pageId))
            .Where(action => _knownActionIds.Add(action.Id))
            .OrderBy(action => action.CreationTime)
            .Select(action => action.Id)
            .ToList();
        if (open.Count == 0)
        {
            return 0;
        }

        var messageId = AddMessage(restoredText, ChatMessageSenderKind.Assistant);
        _actionsByMessage[messageId] = open;
        LatestReply = restoredText;
        LatestReplyHasActions = true;
        LatestReplyIsNotice = false;
        State.NotifyStateChanged();
        ReplyReceived?.Invoke();
        return open.Count;
    }

    public IReadOnlyList<Guid> GetActionIds(ChatMessageDto message) =>
        _actionsByMessage.TryGetValue(message.Id, out var ids) ? ids : Array.Empty<Guid>();

    public Type? ResolveMessageContentType(ChatMessageDto message) =>
        _actionsByMessage.ContainsKey(message.Id) ? typeof(CmsPendingActionList) : null;

    public Dictionary<string, object> ResolveMessageContentParameters(ChatMessageDto message) => new()
    {
        [nameof(CmsPendingActionList.Conversation)] = this,
        [nameof(CmsPendingActionList.ActionIds)] = GetActionIds(message)
    };

    public bool IsFullWidthMessage(ChatMessageDto message) => _actionsByMessage.ContainsKey(message.Id);

    internal async Task OnActionResolvedAsync(CmsPendingActionDto action)
    {
        var outcome = action.Status == CmsPendingActionStatus.Confirmed
            ? action.ResultJson ?? "{}"
            : action.Error ?? string.Empty;
        _actionResults.Add(new ActionResultMemory(
            action.Id.ToString("D"),
            action.Kind.ToString(),
            action.Status.ToString(),
            outcome));

        if (ActionResolved != null)
        {
            await ActionResolved.Invoke(action);
        }
    }

    public void Reset()
    {
        SessionId = null;
        ContextUsage = null;
        _fallbackConversationId = Guid.NewGuid();
        _actionsByMessage.Clear();
        _knownActionIds.Clear();
        _actionResults.Clear();
        DismissLatestReply();
        State.SelectedSessionId = null;
        State.ClearMessages();
        State.NotifyStateChanged();
    }

    /// <summary>Clears the transcript. The next message opens a session; reset itself does not.</summary>
    public Task ResetAsync()
    {
        Reset();
        State.NotifyStateChanged();
        return Task.CompletedTask;
    }

    /// <summary>Section id to heading, from the outline the page sent with this turn.</summary>
    private static IReadOnlyDictionary<string, string?> ReadSectionHeadings(IReadOnlyDictionary<string, string> metadata)
    {
        var headings = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (!metadata.TryGetValue(SufiCMSHooshvareKeys.Context.SectionOutline, out var outlineJson) || string.IsNullOrWhiteSpace(outlineJson))
        {
            return headings;
        }

        try
        {
            using var document = JsonDocument.Parse(outlineJson);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return headings;
            }

            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.Object
                    && item.TryGetProperty("SectionId", out var id)
                    && id.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(id.GetString()))
                {
                    headings[id.GetString()!] = item.TryGetProperty("Heading", out var heading) && heading.ValueKind == JsonValueKind.String
                        ? heading.GetString()
                        : null;
                }
            }
        }
        catch (JsonException)
        {
        }

        return headings;
    }

    private static string SerializeActionResults(IReadOnlyList<ActionResultMemory> results)
    {
        var items = results.Select(result => new Dictionary<string, string>
        {
            ["id"] = result.Id,
            ["kind"] = result.Kind,
            ["status"] = result.Status,
            ["result"] = result.Result
        }).ToList();

        var json = JsonSerializer.Serialize(items);
        if (json.Length <= LastActionResultMaxLength)
        {
            return json;
        }

        foreach (var item in items)
        {
            item["result"] = TrimResult(item["result"], 240);
            json = JsonSerializer.Serialize(items);
            if (json.Length <= LastActionResultMaxLength)
            {
                return json;
            }
        }

        while (items.Count > 1 && json.Length > LastActionResultMaxLength)
        {
            items.RemoveAt(0);
            json = JsonSerializer.Serialize(items);
        }

        if (json.Length > LastActionResultMaxLength && items.Count == 1)
        {
            items[0]["result"] = string.Empty;
            json = JsonSerializer.Serialize(items);
        }

        return json.Length <= LastActionResultMaxLength ? json : "[]";
    }

    private static string TrimResult(string value, int maxLength)
    {
        if (value.Length <= maxLength)
        {
            return value;
        }

        return value[..maxLength];
    }

    private readonly record struct ActionResultMemory(string Id, string Kind, string Status, string Result);

    private bool NeedsComposerSession =>
        AllowComposerAudio || AllowComposerAttachment || AllowComposerContext;

    public async Task<DateTime?> FindLatestActivityAsync()
    {
        var latest = await FindLatestSessionAsync();
        if (latest == null)
        {
            return null;
        }

        return latest.LastMessageTime ?? latest.CreationTime;
    }

    private async Task RestorePersistedTranscriptAsync()
    {
        if (_messages == null)
        {
            return;
        }

        try
        {
            if (!SessionId.HasValue)
            {
                var latest = await FindLatestSessionAsync();
                if (latest == null)
                {
                    return;
                }

                SessionId = latest.Id;
            }

            var page = await _messages.GetListAsync(new GetChatMessageListInput
            {
                SessionId = SessionId.Value,
                MaxResultCount = 100
            });
            State.SelectSession(SessionId.Value);
            State.Messages = page.Items
                .OrderBy(message => message.CreationTime)
                .ThenBy(message => message.Id)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "CMS Hooshvare {HooshvareKey} persisted session could not be restored.", HooshvareKey);
        }
    }

    private async Task<ChatSessionListDto?> FindLatestSessionAsync()
    {
        if (_runtime == null || _catalog == null)
        {
            return null;
        }

        if (HooshvareId == Guid.Empty)
        {
            HooshvareId = await _resolver.ResolveRuntimeIdAsync(HooshvareKey);
        }

        if (HooshvareId == Guid.Empty)
        {
            return null;
        }

        var page = await _sessions.GetMySessionsAsync(new GetMyChatSessionsInput
        {
            AssistantId = HooshvareId,
            ConversationKind = ConversationKind.Assistant,
            Status = ChatSessionStatus.Open,
            MaxResultCount = 100
        });
        if (page?.Items == null)
        {
            return null;
        }

        return page.Items
            .Where(session => session.Status == ChatSessionStatus.Open)
            .Where(PageMatches)
            .OrderByDescending(session => session.LastMessageTime ?? session.CreationTime)
            .FirstOrDefault();
    }

    private bool PageMatches(ChatSessionListDto session)
    {
        if (PageId is not Guid pageId)
        {
            return !HasEntity(session);
        }

        return EntityId(session) == pageId;
    }

    private static bool HasEntity(ChatSessionListDto session) => EntityId(session) != null;

    private static Guid? EntityId(ChatSessionListDto session)
    {
        if (TryEntityId(session, SessionPageIdKey, out var pageId))
        {
            return pageId;
        }

        return TryEntityId(session, AssistantSessionProperties.EntityId, out var entityId) ? entityId : null;
    }

    private static bool TryEntityId(ChatSessionListDto session, string key, out Guid id)
    {
        id = Guid.Empty;
        return session.ExtraProperties.TryGetValue(key, out var value)
            && value != null
            && Guid.TryParse(Convert.ToString(value), out id);
    }

    private async Task EnsureComposerSessionAsync(bool force = false, IDictionary<string, string>? context = null)
    {
        if (SessionId.HasValue || (!force && !NeedsComposerSession))
        {
            return;
        }

        var gate = EntityLocks.GetOrAdd(EntityLockKey(), _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();
        try
        {
            if (SessionId.HasValue)
            {
                return;
            }

            var existing = await FindLatestSessionAsync();
            if (existing != null)
            {
                SessionId = existing.Id;
                State.SelectSession(existing.Id);
                return;
            }

            var entityTitle = context != null && context.TryGetValue("pageTitle", out var title)
                ? title
                : null;
            var extra = new Volo.Abp.Data.ExtraPropertyDictionary
            {
                [AssistantSessionProperties.HooshvareKey] = HooshvareKey,
                [AssistantSessionProperties.HooshvareNameKey] = AssistantSessionProperties.DisplayNameKey(HooshvareKey)
            };
            if (!string.IsNullOrWhiteSpace(HooshvareDisplayName) && !HooshvareDisplayName.Contains(':'))
            {
                extra[AssistantSessionProperties.HooshvareName] = HooshvareDisplayName.Trim();
            }

            if (PageId is Guid pageId)
            {
                extra[SessionPageIdKey] = pageId.ToString("D");
                extra[AssistantSessionProperties.EntityType] = "CmsPage";
                extra[AssistantSessionProperties.EntityId] = pageId.ToString("D");
            }

            if (!string.IsNullOrWhiteSpace(entityTitle))
            {
                extra[AssistantSessionProperties.EntityTitle] = entityTitle.Trim();
            }

            var session = await _sessions.CreateAsync(new CreateChatSessionInput
            {
                ExtraProperties = extra,
                Title = AssistantSessionProperties.Format(extra, HooshvareKey, _ => null),
                AccessMode = AccessMode.Internal,
                ConversationKind = ConversationKind.Assistant,
                ChannelOrigin = ChannelOrigin.Admin,
                AssistantWorkspaceId = WorkspaceId == Guid.Empty ? null : WorkspaceId,
                AssistantId = HooshvareId,
                ExternalOrchestration = true,
                Origin = ChatSessionOrigin.Contextual,
                Participants = CurrentUserId is Guid userId
                    ? new List<AddChatParticipantInput>
                    {
                        new()
                        {
                            UserId = userId,
                            ParticipantKind = ChatMessageSenderKind.Operator
                        }
                    }
                    : new List<AddChatParticipantInput>()
            });
            SessionId = session.Id;
            State.SelectSession(session.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "CMS Hooshvare {HooshvareKey} composer session was not created.", HooshvareKey);
        }
        finally
        {
            gate.Release();
        }
    }

    private string EntityLockKey() => $"{CurrentUserId}:{HooshvareKey}:{PageId}";

    private async Task ApplyComposerCapabilitiesAsync()
    {
        ChatComposerCapabilitiesDto capabilities;
        try
        {
            capabilities = await _composerCapabilities.GetAsync(SessionId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "CMS Hooshvare {HooshvareKey} composer capabilities were unavailable.", HooshvareKey);
            capabilities = new ChatComposerCapabilitiesDto
            {
                CanUseRichComposer = true,
                CanRecordVoice = AllowComposerAudio,
                CanAttachFiles = AllowComposerAttachment,
                MaxFilesPerMessage = AllowComposerAttachment ? 10 : 0,
                MaxVoiceRecordingSeconds = AllowComposerAudio ? 120 : 0,
                AllowedFileTypes = AllowComposerAttachment
                    ? ChatAttachmentAllowedFileTypes.All
                    : ChatAttachmentAllowedFileTypes.None
            };
        }

        capabilities.CanUseRichComposer = capabilities.CanUseRichComposer
            && (AllowComposerEmoji || AllowComposerAudio || AllowComposerAttachment);
        capabilities.CanRecordVoice &= AllowComposerAudio;
        capabilities.CanAttachFiles &= AllowComposerAttachment;
        capabilities.CanShareLocation = false;
        capabilities.CanPickFromGallery = false;
        if (!AllowComposerAttachment)
        {
            capabilities.AllowedFileTypes = ChatAttachmentAllowedFileTypes.None;
            capabilities.MaxFilesPerMessage = 0;
        }

        if (!AllowComposerAudio)
        {
            capabilities.MaxVoiceRecordingSeconds = 0;
        }

        State.ComposerCapabilities = capabilities;
    }

    private async Task<ChatTurnProgressSubscription?> StartProgressAsync()
    {
        try
        {
            var subscription = await ChatTurnProgressSubscription.StartAsync(
                _progressHub,
                progress =>
                {
                    State.ApplyAssistantProgress(progress);
                    return Task.CompletedTask;
                },
                _logger);
            State.BeginProgressTurn(subscription.TurnId);
            return subscription;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "CMS Hooshvare {HooshvareKey} could not subscribe to tool progress.", HooshvareKey);
            return null;
        }
    }

    private async Task StopProgressAsync(ChatTurnProgressSubscription? subscription)
    {
        State.EndProgressTurn();
        if (subscription != null)
        {
            await subscription.DisposeAsync();
        }
    }

    private static bool HasVisibleContextUsage(HooshvareContextUsageDto? usage) =>
        usage != null && (usage.UsedTokens > 0 || usage.Segments.Count > 0);

    private async Task AttachNewActionsAsync(Guid messageId, Guid turnConversationId)
    {
        var actions = await _pendingActions.GetListAsync(new GetCmsPendingActionsInput { HooshvareSessionId = turnConversationId });
        var fresh = actions
            .Where(action => ShowsOnEditorPage(action.PageId, PageId))
            .Where(action => _knownActionIds.Add(action.Id))
            .OrderBy(action => action.CreationTime)
            .Select(action => action.Id)
            .ToList();

        if (fresh.Count > 0)
        {
            _actionsByMessage[messageId] = fresh;
        }
    }

    private List<HooshvareChatMessageDto> BuildConversationHistory()
    {
        return State.Messages
            .Where(message => message.SenderKind is ChatMessageSenderKind.Operator or ChatMessageSenderKind.Assistant)
            .Where(message => !string.IsNullOrWhiteSpace(message.Body))
            // #340: error notices are the assistant failing, not something it said. Replaying them would make
            // the model answer its own failure text as if it were the conversation.
            .Where(message => !ChatMessengerState.IsEphemeralAssistantNotice(message))
            .Select(message => new HooshvareChatMessageDto
            {
                Role = message.SenderKind == ChatMessageSenderKind.Assistant
                    ? SufiAIChatRoles.Assistant
                    : SufiAIChatRoles.User,
                Content = message.Body
            })
            .ToList();
    }

    private Guid AddMessage(string body, ChatMessageSenderKind senderKind)
    {
        var id = Guid.NewGuid();
        State.Messages.Add(new ChatMessageDto
        {
            Id = id,
            SessionId = SessionId ?? Guid.Empty,
            Body = body,
            SenderKind = senderKind,
            SenderUserId = senderKind == ChatMessageSenderKind.Operator ? CurrentUserId : null,
            CreationTime = DateTime.UtcNow
        });
        State.NotifyStateChanged();
        return id;
    }
}
