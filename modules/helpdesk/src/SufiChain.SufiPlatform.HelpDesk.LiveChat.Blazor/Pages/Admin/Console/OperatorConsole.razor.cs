using Microsoft.AspNetCore.Components;

using Microsoft.AspNetCore.Components.Web;

using Microsoft.Extensions.Logging;

using Microsoft.JSInterop;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.HelpDesk;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Handoff;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Permissions;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Typing;

using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Presence;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Ticketing;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Transcripts;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Visitor;

using SufiChain.SufiPlatform.SufiCom.Chat;

using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

using SufiChain.SufiPlatform.HelpDesk.LiveChat.Ai;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

using System.Threading;

using SufiChain.SufiPlatform.UI.Layout;

using SufiChain.SufiPlatform.Users;

using SufiChain.SufiBlazor.Components;



namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Pages.Admin.Console;



public partial class OperatorConsole : LiveChatComponentBase, IAsyncDisposable

{

   private const int HeartbeatIntervalSeconds = 60;

   private const int QueueRefreshIntervalSeconds = 30;

   private const int FallbackPollIntervalSeconds = 30;



    protected static class LoadingKeys

    {

        public const string LoadQueue = "load-queue";

        public const string LoadActive = "load-active";

        public const string LoadAiActive = "load-ai-active";

        public const string LoadTranscript = "load-transcript";

        public const string Action = "action";

    }



    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    [Inject] protected IChatHubClientService HubClientService { get; set; } = default!;

    [Inject] protected IJSRuntime JsRuntime { get; set; } = default!;



    private ElementReference _timelineEndRef;

    private int _lastScrolledMessageCount = -1;

    private Guid? _lastScrolledSessionId;

    private bool _keyboardInsetInstalled;

    private bool _queueOpen;



    private ILiveChatSessionAppService SessionAppService => LazyGetRequiredService(ref _sessionAppService);

    private ILiveChatSessionAppService? _sessionAppService;



    private ILiveChatPresenceAppService PresenceAppService => LazyGetRequiredService(ref _presenceAppService);

    private ILiveChatPresenceAppService? _presenceAppService;



    private ILiveChatInboxAppService InboxAppService => LazyGetRequiredService(ref _inboxAppService);

    private ILiveChatInboxAppService? _inboxAppService;

    private IHelpDeskProjectAppService ProjectAppService => LazyGetRequiredService(ref _projectAppService);

    private IHelpDeskProjectAppService? _projectAppService;



    private ILiveChatTicketAppService TicketAppService => LazyGetRequiredService(ref _ticketAppService);

    private ILiveChatTicketAppService? _ticketAppService;



    private ILiveChatVisitorOnboardingAppService VisitorOnboardingAppService =>

        LazyGetRequiredService(ref _visitorOnboardingAppService);

    private ILiveChatVisitorOnboardingAppService? _visitorOnboardingAppService;



    private IChatComposerCapabilitiesAppService ComposerCapabilitiesAppService => LazyGetRequiredService(ref _composerCapabilitiesAppService);

    private IChatComposerCapabilitiesAppService? _composerCapabilitiesAppService;

    private IChatOperatorHooshvareAppService OperatorHooshvareAppService => LazyGetRequiredService(ref _operatorHooshvareAppService);

    private IChatOperatorHooshvareAppService? _operatorHooshvareAppService;



    private IHooshvareContextUsageAppService HooshvareContextUsageAppService => LazyGetRequiredService(ref _hooshvareContextUsageAppService);

    private IHooshvareContextUsageAppService? _hooshvareContextUsageAppService;



    private IReadOnlyList<LiveChatQueueListDto> _waiting = Array.Empty<LiveChatQueueListDto>();

    private IReadOnlyList<LiveChatQueueListDto> _myActive = Array.Empty<LiveChatQueueListDto>();

    private IReadOnlyList<LiveChatQueueListDto> _aiActive = Array.Empty<LiveChatQueueListDto>();

    private IReadOnlyList<LiveChatSessionListDto> _closed = Array.Empty<LiveChatSessionListDto>();

    private LiveChatSessionDto? _selected;

    private bool _claimOwnsClick;

    private LiveChatTranscriptDto _transcript = new();

    private LiveChatInboxConfigDto? _selectedInbox;

    private readonly Dictionary<Guid, LiveChatInboxConfigDto> _inboxCache = new();



    private string _replyText = string.Empty;
    private bool _suggestingReply;

    private bool _canReply;
    private bool _canViewFormRecords;
    private const string FormsRecordsViewPermission = "SufiForms.Records";

    private bool _operatorTypingSent;

    private DateTime _lastTypingSentUtc = DateTime.MinValue;

    private bool _visitorTyping;

    private int _visitorTypingVersion;

    private readonly Dictionary<Guid, DateTime> _visitorTypingBySessionUtc = new();

    private static readonly TimeSpan VisitorTypingLifetime = TimeSpan.FromSeconds(15);

    private List<Guid> _replyAttachmentFileIds = new();

    private bool _queuesPinned = true;

    private bool _profilePinned;

    private ChatMessageMetadataModel? _replyMetadata;

   private ChatComposerCapabilitiesDto? _operatorComposerCapabilities;

   private HooshvareContextUsageDto? _hooshvareContextUsage;

   // Cached so the Capabilities parameter keeps a stable reference across renders;

   // a fresh DTO on every render forces ChatComposer/SbConversationComposer to

   // re-render on each keystroke and drops textarea focus.

   private RenderFragment? _composerToolbar;

   private static readonly ChatComposerCapabilitiesDto EmptyComposerCapabilities = new()

   {

       CanUseRichComposer = false,

       CanAttachFiles = false,

       CanShareLocation = false,

       CanRecordVoice = false,

       CanPickFromGallery = false,

       CanUseOperatorHooshvare = false,

       MaxFilesPerMessage = 0,

       MaxVoiceRecordingSeconds = 0,

       AllowedFileTypes = ChatAttachmentAllowedFileTypes.None

   };

    private string _presenceStatus = nameof(LiveChatOperatorPresenceStatus.Offline);

    private string _aiDenyReason = string.Empty;

    private Guid? _effectiveAiWorkspaceId;

    private string? _effectiveAiWorkspaceDisplayName;

    private string _filterInboxId = string.Empty;



    private bool _showInternalNotes;

    private bool _isInternalNote;

    private bool _transferDialogOpen;

    private bool _sessionActionsMenuOpen;

    private Guid? _transferOperatorUserId;

    private bool _autoCreateTicketOnClose;



    private bool _inboxAllowAiToOperatorHandoff;

    private bool _inboxAllowOperatorToAiHandoff;

    private bool _inboxAllowCreateTicket;

    private bool _canGiveToAi;

    private bool _ticketingAvailable;



   private Guid? _activeHubSessionId;

   private bool _operatorsGroupJoined;

   private PeriodicTimer? _heartbeatTimer;

   private PeriodicTimer? _queueRefreshTimer;

   private PeriodicTimer? _fallbackPollTimer;

   private CancellationTokenSource? _timerCts;

   private int _disposeOnce;



    protected override async Task OnInitializedAsync()

    {

        PageLayout.Title = L["Menu:LiveChatOperatorConsole"];

        _canReply = await IsGrantedAsync(LiveChatPermissions.Handoff.Default);
        _canViewFormRecords = await IsGrantedAsync(FormsRecordsViewPermission);



       HubClientService.MessageReceived += OnHubMessageReceivedAsync;

       HubClientService.SessionUpdated += OnHubSessionUpdatedAsync;

       HubClientService.QueueChanged += OnHubQueueChangedAsync;

       HubClientService.VisitorTypingChanged += OnVisitorTypingAsync;

       HubClientService.ConnectionClosed += OnHubConnectionClosedAsync;

       HubClientService.Reconnected += OnHubReconnectedAsync;



       await LoadPresenceAsync();

       await RefreshQueuesAsync();

       await LoadInboxOptionsAsync();



      _timerCts = new CancellationTokenSource();

      _heartbeatTimer = new PeriodicTimer(TimeSpan.FromSeconds(HeartbeatIntervalSeconds));

      _queueRefreshTimer = new PeriodicTimer(TimeSpan.FromSeconds(QueueRefreshIntervalSeconds));

      _fallbackPollTimer = new PeriodicTimer(TimeSpan.FromSeconds(FallbackPollIntervalSeconds));

      _ = RunHeartbeatLoopAsync(_timerCts.Token);

      _ = RunQueueRefreshLoopAsync(_timerCts.Token);

      _ = RunFallbackPollLoopAsync(_timerCts.Token);



      try

      {

          await HubClientService.EnsureConnectedAsync();

          await HubClientService.JoinOperatorsAsync();

          _operatorsGroupJoined = true;

      }

      catch (Exception ex)

      {

          _operatorsGroupJoined = false;

          // Hub may be Connected while the operators group join failed (e.g. missing hub

          // principal). Fallback poll keys off this flag, not ConnectionState alone.

          Logger.LogWarning(

              ex,

              "LiveChat operator console failed to join the operators SignalR group; falling back to polling.");

      }

   }



   private Task OnHubConnectionClosedAsync(Exception? error)

   {

       return InvokeAsync(() =>

       {

           _operatorsGroupJoined = false;

           if (error is not null)

           {

               Logger.LogWarning(error, "LiveChat operator console chat hub connection closed.");

           }

       });

   }



   private Task OnHubReconnectedAsync(string? connectionId)

   {

       return InvokeAsync(() => RejoinHubGroupsAsync());

   }



   private async Task RejoinHubGroupsAsync()

   {

       try

       {

           await HubClientService.JoinOperatorsAsync();

           _operatorsGroupJoined = true;



           if (_activeHubSessionId.HasValue)

           {

               var sessionJoined = await HubClientService.JoinSessionAsync(_activeHubSessionId.Value);

               if (!sessionJoined)

               {

                   _activeHubSessionId = null;

               }

               else
               {
                   // sufi-chain#548: re-join the operator-only group after a reconnect so internal notes
                   // for the open conversation keep arriving.
                   await HubClientService.JoinOperatorSessionAsync(_activeHubSessionId.Value);
               }

           }

       }

       catch (Exception ex)

       {

           _operatorsGroupJoined = false;

           Logger.LogWarning(

               ex,

               "LiveChat operator console failed to rejoin SignalR groups after reconnect; falling back to polling.");

       }

   }



    private async Task RunHeartbeatLoopAsync(CancellationToken cancellationToken)

    {

        if (_heartbeatTimer is null)

        {

            return;

        }



        try

        {

            while (await _heartbeatTimer.WaitForNextTickAsync(cancellationToken))

            {

                try

                {

                    await InvokeAsync(() => PresenceAppService.HeartbeatAsync());

                }

                catch

                {

                    // Heartbeat failures are non-fatal; next tick retries.

                }

            }

        }

       catch (OperationCanceledException)

       {

           // Expected on dispose.

       }

   }



   private async Task RunQueueRefreshLoopAsync(CancellationToken cancellationToken)

   {

       if (_queueRefreshTimer is null)

       {

           return;

       }



       try

       {

           while (await _queueRefreshTimer.WaitForNextTickAsync(cancellationToken))

           {

               await InvokeAsync(RefreshQueuesQuietAsync);

           }

       }

       catch (OperationCanceledException)

       {

           // Expected on dispose.

       }

   }



   private async Task RunFallbackPollLoopAsync(CancellationToken cancellationToken)

   {

       if (_fallbackPollTimer is null)

       {

           return;

       }



       try

       {

           while (await _fallbackPollTimer.WaitForNextTickAsync(cancellationToken))

           {

               // Only skip when we successfully joined the operators group (so OperatorQueueChanged

               // pushes keep the sidebar live). A Connected hub with a failed JoinOperatorsAsync

               // must still poll — ConnectionState alone is not enough.

               if (HubClientService.ConnectionState != Microsoft.AspNetCore.SignalR.Client.HubConnectionState.Connected)

               {

                   _operatorsGroupJoined = false;

               }



               if (ChatHubFallbackPoll.ShouldSkip(_operatorsGroupJoined, HubClientService.ConnectionState))

               {

                   continue;

               }



               await InvokeAsync(async () =>

               {

                   // Quiet refresh: no loading-flag churn, so composer focus is preserved.

                   await RefreshQueuesQuietAsync();

                   if (_selected is not null)

                   {

                       await LoadTranscriptAsync();

                   }

               });

           }

       }

       catch (OperationCanceledException)

       {

           // Expected on dispose.

       }

   }



    private async Task LoadPresenceAsync()

    {

        try

        {

            var presence = await PresenceAppService.GetMyStatusAsync();

            _presenceStatus = presence.Status.ToString();

        }

        catch

        {

            _presenceStatus = nameof(LiveChatOperatorPresenceStatus.Offline);

        }

    }



    private async Task RefreshAsync()

    {

        await RefreshQueuesAsync();

        if (_selected is not null)

        {

            await LoadTranscriptAsync();

        }

    }



    private Guid? GetFilterInboxId() =>

        Guid.TryParse(_filterInboxId, out var inboxId) ? inboxId : null;



    private async Task RefreshQueuesAsync()

    {

        var inboxId = GetFilterInboxId();

        await LoadWaitingAsync(inboxId);

        await LoadMyActiveAsync(inboxId);

        await LoadAiActiveAsync(inboxId);

        await LoadClosedAsync(inboxId);

       await RefreshInboxCacheAsync();

   }



   /// <summary>

   /// Background queue refresh that does NOT toggle loading flags, so it never

   /// re-renders the composer or transcript/map. New waiting / active sessions

   /// appear in the sidebar without stealing focus from the composer.

   /// StateHasChanged fires only when queue membership changed.

   /// </summary>

   private async Task RefreshQueuesQuietAsync()

   {

       try

       {

           var inboxId = GetFilterInboxId();

           var waiting = (await SessionAppService.GetWaitingQueueAsync(new GetWaitingQueueInput

           {

               InboxId = inboxId,

               MaxResultCount = 50

           })).Items;

           var myActive = (await SessionAppService.GetMyActiveAsync(inboxId, maxResultCount: 50)).Items;

           var aiActive = (await SessionAppService.GetAiActiveAsync(inboxId, maxResultCount: 50)).Items;



           var changed = !SameQueueIds(_waiting, waiting)

                          || LiveChatQueueRefresh.WaitChanged(_waiting, waiting)

                          || !SameQueueIds(_myActive, myActive)

                          || !SameQueueIds(_aiActive, aiActive);



           _waiting = waiting;

           _myActive = myActive;

           _aiActive = aiActive;

           await RefreshInboxCacheAsync();



           if (changed)

           {

               await InvokeAsync(StateHasChanged);

           }

       }

       catch

       {

           // Background refresh is best-effort.

       }

   }



   private static bool SameQueueIds(IReadOnlyList<LiveChatQueueListDto> a, IReadOnlyList<LiveChatQueueListDto> b)

   {

       if (a.Count != b.Count)

       {

           return false;

       }



       var set = new HashSet<Guid>(a.Select(x => x.Id));

       return b.All(x => set.Contains(x.Id));

   }



    private async Task LoadClosedAsync(Guid? inboxId)
    {
        var result = await SessionAppService.GetListAsync(new GetLiveChatSessionsInput
        {
            InboxId = inboxId,
            ClosedOnly = true,
            MaxResultCount = 20
        });
        _closed = result.Items;
    }

   private async Task LoadWaitingAsync(Guid? inboxId)

    {

        await ExecuteWithLoadingAsync(async () =>

        {

            var result = await SessionAppService.GetWaitingQueueAsync(new GetWaitingQueueInput

            {

                InboxId = inboxId,

                MaxResultCount = 50

            });

            _waiting = result.Items;

        }, LoadingKeys.LoadQueue);

    }



    private async Task LoadMyActiveAsync(Guid? inboxId)

    {

        await ExecuteWithLoadingAsync(async () =>

        {

            var result = await SessionAppService.GetMyActiveAsync(inboxId, maxResultCount: 50);

            _myActive = result.Items;

        }, LoadingKeys.LoadActive);

    }



    private async Task LoadAiActiveAsync(Guid? inboxId)

    {

        await ExecuteWithLoadingAsync(async () =>

        {

            var result = await SessionAppService.GetAiActiveAsync(inboxId, maxResultCount: 50);

            _aiActive = result.Items;

        }, LoadingKeys.LoadAiActive);

    }



    private async Task LoadInboxOptionsAsync()
    {
        try
        {
            var projects = await ProjectAppService.GetListAsync(new GetHelpDeskProjectsInput
            {
                MaxResultCount = 50,
                IsActive = true
            });
            foreach (var project in projects.Items)
            {
                var inboxes = await InboxAppService.GetListByProjectAsync(project.Id, includeInactive: false);
                foreach (var inbox in inboxes.Items)
                {
                    _inboxCache[inbox.Id] = inbox;
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "LiveChat operator console could not load the inbox list.");
        }
    }

    private async Task RefreshInboxCacheAsync()

    {

        var projectIds = _waiting

            .Concat(_myActive)

            .Concat(_aiActive)

            .Select(x => x.ProjectId)

            .Distinct()

            .ToList();



        foreach (var projectId in projectIds)

        {

            if (_inboxCache.Values.Any(x => x.ProjectId == projectId))

            {

                continue;

            }



            var inboxes = await InboxAppService.GetListByProjectAsync(projectId, includeInactive: true);

            foreach (var inbox in inboxes.Items)

            {

                _inboxCache[inbox.Id] = inbox;

            }

        }

    }



    private async Task OnFilterInboxChangedAsync(string? value)

    {

        _filterInboxId = value ?? string.Empty;

        await RefreshQueuesAsync();

    }



    private async Task OnPresenceStatusChangedAsync(string? value)

    {

        _presenceStatus = value ?? nameof(LiveChatOperatorPresenceStatus.Online);

        await ExecuteWithLoadingAsync(async () =>

        {

            await PresenceAppService.SetStatusAsync(new SetPresenceInput

            {

                Status = Enum.TryParse<LiveChatOperatorPresenceStatus>(_presenceStatus, out var parsed)

                    ? parsed

                    : LiveChatOperatorPresenceStatus.Online

            });

        }, LoadingKeys.Action);

    }



    private async Task TakeNextAsync()

    {

        if (_waiting.Count == 0)

        {

            return;

        }



        await ClaimAsync(_waiting[0].Id);

    }



    private async Task ClaimAsync(Guid sessionProfileId)

    {

        // Set before any await so the row's click, which can still bubble, does not also select.

        _claimOwnsClick = true;

        try

        {

            await ExecuteWithLoadingAsync(async () =>

            {

                AdoptSelectedSession(await SessionAppService.ClaimAsync(sessionProfileId));

                await AfterSessionSelectedAsync(refreshQueues: false);

            }, LoadingKeys.Action);

        }

        finally

        {

            _claimOwnsClick = false;

        }



        // Replace the queue after the click handler returns so the button is not disposed mid-event.

        await RefreshQueuesQuietAsync();

    }



    private async Task SelectSessionAsync(Guid sessionProfileId)

    {

        if (!LiveChatClaimInteraction.RowShouldSelect(_claimOwnsClick))

        {

            return;

        }



        _sessionActionsMenuOpen = false;

        _isInternalNote = false;

        _lastScrolledMessageCount = -1;

        await ExecuteWithLoadingAsync(async () =>

        {

            AdoptSelectedSession(await SessionAppService.GetAsync(sessionProfileId));

            await AfterSessionSelectedAsync();

        }, LoadingKeys.LoadTranscript);

    }



    private Task OnQueueItemKeyDownAsync(KeyboardEventArgs args, Guid sessionProfileId)

    {

        if (args.Key is "Enter" or " ")

        {

            return SelectSessionAsync(sessionProfileId);

        }



        return Task.CompletedTask;

    }



    protected override async Task OnAfterRenderAsync(bool firstRender)

    {

        if (firstRender && !_keyboardInsetInstalled)

        {

            _keyboardInsetInstalled = true;

            try

            {

                var module = await JsRuntime.InvokeAsync<IJSObjectReference>(

                    "import",

                    "./_content/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/js/sufi-keyboard-inset.js");

                await module.InvokeVoidAsync("installKeyboardInset");

            }

            catch

            {

                // The composer stays at the layout bottom when the inset module is missing.

            }

        }



        await ScrollTranscriptToEndAsync();

    }



    private async Task ScrollTranscriptToEndAsync()

    {

        if (_selected is null)

        {

            _lastScrolledSessionId = null;

            _lastScrolledMessageCount = -1;

            return;

        }



        var messageCount = _transcript.Messages?.Count ?? 0;

        var sessionChanged = _lastScrolledSessionId != _selected.Id;

        if (!sessionChanged && messageCount == _lastScrolledMessageCount)

        {

            return;

        }



        _lastScrolledSessionId = _selected.Id;

        _lastScrolledMessageCount = messageCount;



        try

        {

            await JsRuntime.InvokeVoidAsync(

                "SufiBlazor.dom.scrollIntoView",

                _timelineEndRef,

                new { behavior = sessionChanged ? "auto" : "smooth", block = "end" });

        }

        catch (Exception ex) when (LiveChatClaimInteraction.ScrollFailureIsBenign(ex))

        {

            // A missing scroll helper must not tear the circuit down after Claim selects a session.

        }

    }



    private async Task AfterSessionSelectedAsync(bool refreshQueues = true)

    {

        _aiDenyReason = string.Empty;

        await LoadTranscriptAsync();

        await ResolveInboxFlagsAsync();

        await LoadComposerCapabilitiesAsync();

        await LoadHooshvareContextUsageAsync();

        await JoinHubSessionAsync();

        if (refreshQueues)

        {

            await RefreshQueuesAsync();

        }

    }



    private async Task LoadComposerCapabilitiesAsync()

    {

        if (_selected is null)

        {

            _operatorComposerCapabilities = null;

            return;

        }



        _operatorComposerCapabilities = await ComposerCapabilitiesAppService.GetAsync(_selected.ChatSessionId);
        _operatorComposerCapabilities.CanUseOperatorHooshvare = false;

    }



    private async Task JoinHubSessionAsync()

    {

        if (_selected is null)

        {

            return;

        }



        try

        {

            await HubClientService.EnsureConnectedAsync();

            if (_activeHubSessionId.HasValue && _activeHubSessionId != _selected.ChatSessionId)

            {

                await HubClientService.LeaveSessionAsync(_activeHubSessionId.Value);
                await HubClientService.LeaveOperatorSessionAsync(_activeHubSessionId.Value);

            }



            var joined = await HubClientService.JoinSessionAsync(_selected.ChatSessionId);

            if (joined)

            {

                _activeHubSessionId = _selected.ChatSessionId;

                // sufi-chain#548: internal notes are pushed only to the operator-only group, so the console
                // needs both joins for this conversation. A refusal is not fatal - the note still saves.
                await HubClientService.JoinOperatorSessionAsync(_selected.ChatSessionId);
            }

        }

        catch

        {

            // Real-time is optional; polling covers transcript refresh.

        }

    }



    private async Task LoadTranscriptAsync()

    {

        if (_selected is null)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            _transcript = await SessionAppService.GetTranscriptAsync(new GetLiveChatTranscriptInput

            {

                SessionProfileId = _selected.Id,

                IncludeInternal = _showInternalNotes

            });

        }, LoadingKeys.LoadTranscript);

    }



   private async Task LoadHooshvareContextUsageAsync()

   {

       if (_selected is null)

       {

          SetHooshvareContextUsage(null);

          return;

      }



      // A hooshvare context session only exists for chats where AI is (or was) in use,

      // i.e. the session is bound to an AI workspace. For pure operator sessions there

      // is no HooshvareContextSession row, so calling GetSessionUsageAsync would throw

      // EntityNotFoundException on every selection and every reply. Skip the call

      // entirely when no AI workspace is bound to this session.

      if (_selected.AiWorkspaceId is not Guid workspaceId || workspaceId == Guid.Empty)

      {

          SetHooshvareContextUsage(null);

          return;

      }



      try

      {

          var session = await HooshvareContextUsageAppService.GetSessionUsageAsync(_selected.ChatSessionId);

          SetHooshvareContextUsage(session?.Usage);

      }

      catch

      {

          SetHooshvareContextUsage(null);

      }

   }



    private async Task OnShowInternalNotesChangedAsync(bool value)

    {

        _showInternalNotes = value;

        await LoadTranscriptAsync();

    }



    private async Task OnInternalNoteChangedAsync(bool value)

    {

        _isInternalNote = value;

        if (_isInternalNote && !_showInternalNotes)

        {

            _showInternalNotes = true;

            await LoadTranscriptAsync();

            return;

        }



        await InvokeAsync(StateHasChanged);

    }



    private async Task ResolveInboxFlagsAsync()

    {

        if (_selected is null)

        {

            return;

        }



        var inboxes = await InboxAppService.GetListByProjectAsync(_selected.ProjectId, includeInactive: true);

        var inbox = inboxes.Items.FirstOrDefault(i => i.Id == _selected.InboxId);

        if (inbox is null)

        {

            _selectedInbox = null;

            return;

        }



        _selectedInbox = inbox;

        _inboxCache[inbox.Id] = inbox;



        _inboxAllowAiToOperatorHandoff = inbox.AllowAiToOperatorHandoff;

        _inboxAllowOperatorToAiHandoff = inbox.AllowOperatorToAiHandoff && inbox.AiEnabled;

        _inboxAllowCreateTicket = inbox.AllowCreateTicket;

        _autoCreateTicketOnClose = inbox.AutoCreateTicketOnClose;

        _effectiveAiWorkspaceId = _selected.AiWorkspaceId ?? inbox.EffectiveAiWorkspaceId;

        _effectiveAiWorkspaceDisplayName = _selected.AiWorkspaceDisplayName ?? inbox.EffectiveAiWorkspaceName;

        _canGiveToAi = _inboxAllowOperatorToAiHandoff

                       && _effectiveAiWorkspaceId is Guid workspaceId

                       && workspaceId != Guid.Empty;



        _ticketingAvailable = await TicketAppService.IsTicketingAvailableAsync();

    }



    private async Task TakeOverAsync()

    {

        if (_selected is null)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            AdoptSelectedSession(await SessionAppService.TakeOverAsync(_selected.Id));

            await AfterHandoffAsync();

        }, LoadingKeys.Action);

    }



    private async Task GiveToAiAsync()

    {

        if (_selected is null || !_canGiveToAi)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            AdoptSelectedSession(await SessionAppService.TransferToAiAsync(_selected.Id, new TransferToAiInput

            {

                WorkspaceId = _effectiveAiWorkspaceId

            }));

            await AfterHandoffAsync();

        }, LoadingKeys.Action);

    }

    private async Task SuggestReplyAsync()
    {
        if (_selected is null || _suggestingReply)
        {
            return;
        }

        var prompt = LiveChatSuggestReply.BuildPrompt(_transcript.Messages);
        if (!_transcript.Messages.Any(message => !string.IsNullOrWhiteSpace(message.Body)))
        {
            await Message.WarnAsync(L["LiveChat:SuggestReplyNeedMessages"]);
            return;
        }

        _suggestingReply = true;
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(LiveChatSuggestReply.ResponseWaitSeconds));
            var assist = OperatorHooshvareAppService.AssistAsync(new ChatOperatorHooshvareInput
            {
                SessionId = _selected.ChatSessionId,
                Prompt = prompt,
                Operation = ChatOperatorHooshvareOperation.GenerateFromPrompt
            });
            var completed = await Task.WhenAny(assist, Task.Delay(Timeout.Infinite, timeout.Token));
            if (completed != assist)
            {
                await Message.WarnAsync(L["LiveChat:SuggestReplyTimeout"]);
                return;
            }

            var result = await assist;
            if (string.IsNullOrWhiteSpace(result.SuggestedText))
            {
                await Message.WarnAsync(L["LiveChat:SuggestReplyEmpty"]);
                return;
            }

            _replyText = result.SuggestedText.Trim();
            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
            await Message.WarnAsync(L["LiveChat:SuggestReplyTimeout"]);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _suggestingReply = false;
        }
    }



    private async Task ReturnToQueueAsync()

    {

        if (_selected is null)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            AdoptSelectedSession(await SessionAppService.ReturnToWaitingAsync(_selected.Id));

            await AfterHandoffAsync(clearSelection: true);

        }, LoadingKeys.Action);

    }



    private void OpenTransferDialog()

    {

        _transferOperatorUserId = null;

        _transferDialogOpen = true;

    }



    private async Task ConfirmTransferAsync()

    {

        if (_selected is null || !_transferOperatorUserId.HasValue)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            AdoptSelectedSession(await SessionAppService.TransferToOperatorAsync(_selected.Id, new TransferToOperatorInput

            {

                OperatorUserId = _transferOperatorUserId.Value

            }));

            _transferDialogOpen = false;

            await Message.SuccessAsync(L["LiveChat:Transferred"]);

            await AfterHandoffAsync(clearSelection: true);

        }, LoadingKeys.Action);

    }



    private async Task SendContactInvitationAsync()

    {

        if (_selected?.ContactId is null)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            await VisitorOnboardingAppService.SendInvitationAsync(_selected.Id);

            await Message.SuccessAsync(L["LiveChat:InvitationSent"]);

            AdoptSelectedSession(await SessionAppService.GetAsync(_selected.Id));

        }, LoadingKeys.Action);

    }



    private async Task CreateContactUserAsync()

    {

        if (_selected?.ContactId is null || _selected.ContactIsOnboarded)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            var result = await VisitorOnboardingAppService.CreateUserAndSendCredentialsAsync(

                new CreateLiveChatSessionUserInput

                {

                    SessionProfileId = _selected.Id

                });



            await Message.SuccessAsync(

                string.Format(L["LiveChat:UserCreatedCredentialsSent"].Value, result.UserName));

            AdoptSelectedSession(await SessionAppService.GetAsync(_selected.Id));

        }, LoadingKeys.Action);

    }



    private async Task AfterHandoffAsync(bool clearSelection = false)

    {

        if (clearSelection)

        {

            if (_activeHubSessionId.HasValue)

            {

                try

                {

                    await HubClientService.LeaveSessionAsync(_activeHubSessionId.Value);

                }

                catch

                {

                    // Non-fatal.

                }



                _activeHubSessionId = null;

            }



           AdoptSelectedSession(null);

           _transcript = new LiveChatTranscriptDto();

           _selectedInbox = null;

           SetHooshvareContextUsage(null);

       }

        else if (_selected is not null)

        {

            await LoadTranscriptAsync();

            await ResolveInboxFlagsAsync();

            await LoadComposerCapabilitiesAsync();

            await LoadHooshvareContextUsageAsync();

        }



        await RefreshQueuesAsync();

    }



    private async Task CreateTicketAsync()

    {

        if (_selected is null || !_ticketingAvailable)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            var result = await TicketAppService.CreateFromChatAsync(new CreateTicketFromChatInput

            {

                SessionProfileId = _selected.Id

            });



            if (result.Created)

            {

                await Message.SuccessAsync(L["LiveChat:CreateTicket"] + ": " + result.TicketNumber);

            }

            else

            {

                _aiDenyReason = result.Message ?? L["LiveChat:AiDenied"].Value;

            }

        }, LoadingKeys.Action);

    }



    private async Task CloseAsync()

    {

        if (_selected is null)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            AdoptSelectedSession(await SessionAppService.CloseAsync(_selected.Id));

            await Message.SuccessAsync(L["LiveChat:SessionClosedSuccess"]);

            await AfterHandoffAsync(clearSelection: true);

        }, LoadingKeys.Action);

    }



    /// <summary>

    /// Admin bulk-close: clears every still-open (abandoned/dev-test) session so the

    /// console queues reflect only genuinely active chats. Closes all open sessions

    /// regardless of age, then refreshes the queues.

    /// </summary>

    private async Task CloseOpenSessionsAsync()

    {

        await ExecuteWithLoadingAsync(async () =>

        {

            var result = await SessionAppService.BulkCloseAsync(new BulkCloseSessionsInput

            {

                CloseAllOpen = true

            });



            if (result.ClosedCount == 0)

            {

                await Message.InfoAsync(L["LiveChat:NoOpenSessions"]);

            }

            else

            {

                await Message.SuccessAsync(

                    string.Format(L["LiveChat:SessionsClosedCount"].Value, result.ClosedCount));

            }



            // The selected session is likely among those closed; drop it so the stale

            // transcript does not linger and reload the queues.

            await AfterHandoffAsync(clearSelection: true);

        }, LoadingKeys.Action);

    }



    private async Task SendReplyAsync(ChatComposerSendRequest request)

    {

        var hasContent = !string.IsNullOrWhiteSpace(request.Body) ||

                         request.AttachmentFileIds.Count > 0 ||

                         request.Metadata != null;



        if (_selected is null || !hasContent)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            var sent = await SessionAppService.SendOperatorReplyAsync(_selected.Id, new SendOperatorReplyInput

            {

                Body = request.Body,

                AttachmentFileIds = request.AttachmentFileIds,

                Metadata = request.Metadata,

                IsInternal = request.IsInternal

            });

            if (sent.Id != Guid.Empty && _transcript.Messages.All(x => x.Id != sent.Id))

            {

                _transcript.Messages.Add(sent);

            }

            _replyText = string.Empty;

            await PublishOperatorTypingAsync(string.Empty);

            _replyAttachmentFileIds = new List<Guid>();

            _replyMetadata = null;

            _isInternalNote = false;

            if (request.IsInternal)

            {

                _showInternalNotes = true;

            }



            await LoadTranscriptAsync();

            await LoadHooshvareContextUsageAsync();

        }, LoadingKeys.Action);

    }



    private Task OnReplyDraftChangedAsync(string draft)

    {

        _replyText = draft;

        return Task.CompletedTask;

    }



    private Task OnOperatorTypingAsync(string draft)
    {
        _replyText = draft ?? string.Empty;
        return PublishOperatorTypingAsync(draft);
    }

    protected string ReplyDraft => _replyText;

    protected void SetReplyDraft(string value) => _replyText = value ?? string.Empty;

    protected void AdoptSelectedSession(LiveChatSessionDto? session)
    {
        if (session?.Id != _selected?.Id)
        {
            _replyText = string.Empty;
            _replyAttachmentFileIds = new List<Guid>();
            _replyMetadata = null;
            _isInternalNote = false;
            _operatorTypingSent = false;
        }

        _selected = session;
    }



    private async Task PublishOperatorTypingAsync(string? draft)

    {

        if (_selected is null)

        {

            return;

        }



        var typing = !_isInternalNote && !string.IsNullOrWhiteSpace(draft);

        var now = DateTime.UtcNow;

        if (!LiveChatTypingThrottle.ShouldSend(
                typing,
                _operatorTypingSent,
                now,
                _lastTypingSentUtc,
                TimeSpan.FromSeconds(3)))

        {

            return;

        }



        _operatorTypingSent = typing;

        _lastTypingSentUtc = now;

        try

        {

            await HubClientService.NotifyTypingAsync(_selected.ChatSessionId, typing);

        }

        catch (Exception ex)

        {

            // Once per session per minute: surface the exception type without tokens.
            if (_selected is not null &&
                (now - _lastTypingWarningUtc < TimeSpan.FromMinutes(1) &&
                 _lastTypingWarningSessionId == _selected.ChatSessionId))
            {
                return;
            }

            _lastTypingWarningUtc = now;
            _lastTypingWarningSessionId = _selected?.ChatSessionId;
            Logger.LogWarning(
                ex,
                "LiveChat operator typing notice was not sent. ExceptionType={ExceptionType}",
                ex.GetType().Name);

        }

    }

    private DateTime _lastTypingWarningUtc = DateTime.MinValue;
    private Guid? _lastTypingWarningSessionId;

    private Task OnVisitorTypingAsync(ChatTypingDto notice)
    {
        if (notice.SessionId == Guid.Empty)
        {
            return Task.CompletedTask;
        }

        return InvokeAsync(async () =>
        {
            if (notice.IsTyping)
            {
                _visitorTypingBySessionUtc[notice.SessionId] = DateTime.UtcNow;
            }
            else
            {
                _visitorTypingBySessionUtc.Remove(notice.SessionId);
            }

            if (_selected?.ChatSessionId == notice.SessionId)
            {
                var version = Interlocked.Increment(ref _visitorTypingVersion);
                _visitorTyping = notice.IsTyping;
                StateHasChanged();
                if (!notice.IsTyping)
                {
                    return;
                }

                try
                {
                    await Task.Delay(VisitorTypingLifetime);
                }
                catch (TaskCanceledException)
                {
                    return;
                }

                if (version == _visitorTypingVersion)
                {
                    _visitorTyping = false;
                    _visitorTypingBySessionUtc.Remove(notice.SessionId);
                    await InvokeAsync(StateHasChanged);
                }

                return;
            }

            StateHasChanged();
            if (notice.IsTyping)
            {
                _ = ClearVisitorTypingRowAfterAsync(notice.SessionId);
            }
        });
    }

    private async Task ClearVisitorTypingRowAfterAsync(Guid sessionId)
    {
        try
        {
            await Task.Delay(VisitorTypingLifetime);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        await InvokeAsync(() =>
        {
            if (_visitorTypingBySessionUtc.TryGetValue(sessionId, out var started) &&
                DateTime.UtcNow - started >= VisitorTypingLifetime)
            {
                _visitorTypingBySessionUtc.Remove(sessionId);
                StateHasChanged();
            }
        });
    }

    private bool IsVisitorTyping(Guid chatSessionId) =>
        _visitorTypingBySessionUtc.ContainsKey(chatSessionId);



    private Task OnReplyAttachmentsChangedAsync(List<Guid> attachmentFileIds)

    {

        _replyAttachmentFileIds = attachmentFileIds;

        return Task.CompletedTask;

    }



    private Task OnReplyMetadataChangedAsync(ChatMessageMetadataModel? metadata)

    {

        _replyMetadata = metadata;

        return Task.CompletedTask;

    }



    private Task OnHubMessageReceivedAsync(ChatMessageDto message)

    {

        return InvokeAsync(async () =>

        {

            if (_selected is null || message.SessionId != _selected.ChatSessionId)

            {

                return;

            }



            if (_transcript.Messages.All(x => x.Id != message.Id))

            {

                _transcript.Messages.Add(message);

            }



            await RefreshHooshvareContextUsageAfterAiAsync(message.SessionId, _hooshvareContextUsage?.UsedTokens);

            await InvokeAsync(StateHasChanged);

        });

    }



    private Task OnHubSessionUpdatedAsync(ChatSessionDto session)

    {

        return InvokeAsync(() =>

        {

            if (_selected is null || session.Id != _selected.ChatSessionId)

            {

                return;

            }



            _transcript.Session = session;

            StateHasChanged();

        });

    }



   /// <summary>

   /// Operator-wide queue membership changed (new waiting session, handoff,

   /// close, etc.). Re-fetches the sidebar quietly (no loading churn, so the

   /// composer/map are never re-rendered) and only re-renders when changed.

   /// </summary>

   private Task OnHubQueueChangedAsync()

   {

       return InvokeAsync(RefreshQueuesQuietAsync);

   }



    protected string GetConsoleShellClass()

    {

        var classes = new List<string>();

        if (_queuesPinned)

        {

            classes.Add("livechat-operator-console--queues-pinned");

        }



        if (_profilePinned)

        {

            classes.Add("livechat-operator-console--profile-pinned");

        }



        if (_selected is not null)

        {

            classes.Add("livechat-operator-console--has-session");

        }



        if (_queueOpen)

        {

            classes.Add("livechat-operator-console--queue-open");

        }



        return string.Join(' ', classes);

    }



    protected void ToggleQueue()

    {

        _queueOpen = !_queueOpen;

    }



    protected Task OnQueuesPinnedChangedAsync(bool pinned)

    {

        _queuesPinned = pinned;

        return Task.CompletedTask;

    }



    protected Task OnProfilePinnedChangedAsync(bool pinned)

    {

        _profilePinned = pinned;

        return Task.CompletedTask;

    }



    protected string GetInboxName(Guid inboxId) =>

        _inboxCache.TryGetValue(inboxId, out var inbox) ? inbox.Name : L["LiveChat:Inbox"].Value;



    protected string FormatWaitTime(int? waitingSeconds)

    {

        return LiveChatQueueRefresh.FormatWait(waitingSeconds);

    }



    protected string GetVisitorLabel(LiveChatQueueListDto item) =>

        item.VisitorDisplayName

        ?? (item.IsAnonymous ? L["LiveChat:Anonymous"].Value : L["LiveChat:Visitor"].Value);



    protected string GetVisitorLabel(LiveChatSessionDto session) =>

        session.VisitorDisplayName

        ?? (session.IsAnonymous ? L["LiveChat:Anonymous"].Value : L["LiveChat:Visitor"].Value);



    protected string GetAuthLabel(LiveChatQueueListDto item) =>

        item.IsAnonymous ? L["LiveChat:Anonymous"].Value : L["LiveChat:Authenticated"].Value;



    protected string GetVisitorInitials(string? displayName, bool isAnonymous)

    {

        if (isAnonymous || string.IsNullOrWhiteSpace(displayName))

        {

            return "?";

        }



        var parts = displayName

            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length == 0)

        {

            return "?";

        }



        if (parts.Length == 1)

        {

            return parts[0].Length >= 1

                ? parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant()

                : "?";

        }



        var first = parts[0][0];

        var last = parts[^1][0];

        return string.Concat(first, last).ToUpperInvariant();

    }



    protected string GetQueueItemMeta(LiveChatQueueListDto item, bool includeWaitTime)

    {

        var parts = new List<string> { GetInboxName(item.InboxId), GetAuthLabel(item) };

        if (includeWaitTime)

        {

            parts.Add($"{L["LiveChat:WaitTime"]}: {FormatWaitTime(item.WaitingSeconds)}");

        }



        return string.Join(" · ", parts);

    }



    protected bool IsSelected(Guid sessionProfileId) => _selected?.Id == sessionProfileId;



    protected string GetQueueItemClass(Guid sessionProfileId, bool warning = false)

    {

        return LiveChatQueueRefresh.ItemClass(IsSelected(sessionProfileId), warning);

    }



    private Task CloseSessionActionsMenuAsync()

    {

        _sessionActionsMenuOpen = false;

        return Task.CompletedTask;

    }



    private async Task ReturnToQueueFromMenuAsync()

    {

        await CloseSessionActionsMenuAsync();

        await ReturnToQueueAsync();

    }



    private async Task CloseFromMenuAsync()

    {

        await CloseSessionActionsMenuAsync();

        await CloseAsync();

    }



    protected bool IsComposerEnabled() =>

        _selected?.HandoffMode == HandoffMode.Operator || _isInternalNote;



    protected string GetComposerHint()

    {

        if (_isInternalNote || _selected?.HandoffMode == HandoffMode.Operator)

        {

            return string.Empty;

        }



        return _selected?.HandoffMode switch

        {

            HandoffMode.Ai => L["LiveChat:ComposerDisabledAi"].Value,

            HandoffMode.Waiting => L["LiveChat:ComposerDisabledWaiting"].Value,

            _ => string.Empty

        };

    }



    protected string? GetTakeOverTooltip() =>

        _inboxAllowAiToOperatorHandoff ? null : L["LiveChat:TooltipTakeOverDisabled"].Value;



    protected string? GetGiveToAiTooltip()

    {

        if (!_inboxAllowOperatorToAiHandoff)

        {

            return L["LiveChat:TooltipHandoffDisabled"].Value;

        }



        if (_effectiveAiWorkspaceId is not Guid workspaceId || workspaceId == Guid.Empty)

        {

            return L["LiveChat:TooltipNoWorkspace"].Value;

        }



        return null;

    }



    protected string? GetCreateTicketTooltip()

    {

        if (!_inboxAllowCreateTicket)

        {

            return L["LiveChat:TooltipCreateTicketDisabled"].Value;

        }



        if (!_ticketingAvailable)

        {

            return L["LiveChat:TooltipTicketingUnavailable"].Value;

        }



        return null;

    }



    protected string? GetCloseTooltip() =>

        _autoCreateTicketOnClose ? L["LiveChat:TooltipAutoTicketOnClose"].Value : null;



   protected ChatComposerCapabilitiesDto GetOperatorComposerCapabilities()

   {

       return _operatorComposerCapabilities ?? EmptyComposerCapabilities;

   }



   // Cached RenderFragment so the ComposerToolbar parameter keeps a stable reference.

   // Returning a fresh delegate on each property access forces ChatComposer to

   // re-render on every keystroke and drops textarea focus. Rebuilt only when

   // _hooshvareContextUsage actually changes (see RebuildComposerToolbar).

   protected RenderFragment? ComposerToolbarFragment => _composerToolbar;



  private void RebuildComposerToolbar()

  {

      _composerToolbar = _hooshvareContextUsage == null

          ? null

          : builder =>

          {

              builder.OpenComponent<HooshvareContextUsageToolbar>(0);

              builder.AddAttribute(1, nameof(HooshvareContextUsageToolbar.Usage), _hooshvareContextUsage);

              builder.AddAttribute(2, nameof(HooshvareContextUsageToolbar.UsageChanged),

                  EventCallback.Factory.Create<HooshvareContextUsageDto?>(this, OnContextUsageChangedAsync));

              builder.AddAttribute(3, nameof(HooshvareContextUsageToolbar.MessagesCleared),

                  EventCallback.Factory.Create(this, OnMessagesClearedAsync));

              builder.CloseComponent();

          };

  }



   // Centralized setter: every _hooshvareContextUsage assignment must go through

   // here so the cached composer toolbar fragment is rebuilt exactly once per

   // real change, keeping the ComposerToolbar parameter identity stable.

   private void SetHooshvareContextUsage(HooshvareContextUsageDto? usage)

   {

       _hooshvareContextUsage = usage;

       RebuildComposerToolbar();

   }



    private Task OnContextUsageChangedAsync(HooshvareContextUsageDto? usage)

    {

        Logger.LogInformation(

            "Live chat operator console received context usage update. SessionId={SessionId} UsedTokens={UsedTokens}",

            usage?.SessionId,

            usage?.UsedTokens);

        SetHooshvareContextUsage(usage);

        return InvokeAsync(StateHasChanged);

    }



    private async Task OnMessagesClearedAsync()

    {

        Logger.LogInformation("Live chat operator console transcript reload started.");

        await LoadTranscriptAsync();

        Logger.LogInformation("Live chat operator console transcript reload completed.");

        await InvokeAsync(StateHasChanged);

    }



    private async Task RefreshHooshvareContextUsageAfterAiAsync(Guid sessionId, int? previousUsedTokens)

    {

        var delays = new[] { 100, 300, 700 };

        for (var attempt = 0; attempt <= delays.Length; attempt++)

        {

            if (attempt > 0)

            {

                await Task.Delay(delays[attempt - 1], ComponentCancellationToken);

            }



            await LoadHooshvareContextUsageAsync();

            Logger.LogDebug(

                "Live chat operator console hooshvare context refresh completed. SessionId={SessionId} Attempt={Attempt} UsedTokens={UsedTokens}",

                sessionId,

                attempt + 1,

                _hooshvareContextUsage?.UsedTokens);



            if (_hooshvareContextUsage?.SessionId == sessionId &&

                previousUsedTokens.HasValue &&

                _hooshvareContextUsage.UsedTokens != previousUsedTokens.Value)

            {

                return;

            }



            if (_hooshvareContextUsage?.SessionId == sessionId &&

                !previousUsedTokens.HasValue &&

                _hooshvareContextUsage.UsedTokens > 0)

            {

                return;

            }

        }

    }



    protected RenderFragment? RenderOperatorContextPanel => _hooshvareContextUsage == null

        ? null

        : builder =>

        {

            builder.OpenComponent<HooshvareContextUsagePanel>(0);

            builder.AddAttribute(1, nameof(HooshvareContextUsagePanel.Usage), _hooshvareContextUsage);

            builder.AddAttribute(2, nameof(HooshvareContextUsagePanel.UsageChanged),

                EventCallback.Factory.Create<HooshvareContextUsageDto?>(this, OnContextUsageChangedAsync));

            builder.AddAttribute(3, nameof(HooshvareContextUsagePanel.MessagesCleared),

                EventCallback.Factory.Create(this, OnMessagesClearedAsync));

            builder.CloseComponent();

        };



    protected SbColor GetHandoffColor(HandoffMode mode) => mode switch

    {

        HandoffMode.Waiting => SbColor.Warning,

        HandoffMode.Operator => SbColor.Success,

        HandoffMode.Ai => SbColor.Primary,

        _ => SbColor.Muted

    };



    protected string GetHandoffText(HandoffMode mode) => L[$"HandoffMode:{mode}"].Value;



    protected string GetHandoffReasonText(LiveChatHandoffReason reason) =>

        L[$"LiveChatHandoffReason:{reason}"].Value;



   public async ValueTask DisposeAsync()

   {

       if (Interlocked.Exchange(ref _disposeOnce, 1) != 0)

       {

           return;

       }



       HubClientService.MessageReceived -= OnHubMessageReceivedAsync;

       HubClientService.SessionUpdated -= OnHubSessionUpdatedAsync;

       HubClientService.QueueChanged -= OnHubQueueChangedAsync;

       HubClientService.VisitorTypingChanged -= OnVisitorTypingAsync;

       HubClientService.ConnectionClosed -= OnHubConnectionClosedAsync;

       HubClientService.Reconnected -= OnHubReconnectedAsync;



       _operatorsGroupJoined = false;



       try

       {

           await HubClientService.LeaveOperatorsAsync();

       }

       catch

       {

           // Non-fatal on dispose.

       }



       var timerCts = Interlocked.Exchange(ref _timerCts, null);

       CancelCancellationSource(timerCts);



       _heartbeatTimer?.Dispose();

       _queueRefreshTimer?.Dispose();

       _fallbackPollTimer?.Dispose();

       await DisposeCancellationSourceAsync(timerCts);



        if (_activeHubSessionId.HasValue)

        {

            try

            {

                await HubClientService.LeaveSessionAsync(_activeHubSessionId.Value);

            }

            catch

            {

                // Non-fatal on dispose.

            }

        }

    }

   private static void CancelCancellationSource(CancellationTokenSource? source)
   {
       if (source is null)
       {
           return;
       }

       try
       {
           source.Cancel();
       }
       catch (ObjectDisposedException)
       {
           // Another teardown path already disposed the source.
       }
   }

}

