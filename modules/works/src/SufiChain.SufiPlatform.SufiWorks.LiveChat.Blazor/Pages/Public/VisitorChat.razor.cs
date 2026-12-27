using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using System.Globalization;
using System.Text.Json;
using System.Web;
using SufiChain.SufiPlatform.Account;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.LiveChat;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.UI.Browser;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Typing;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Pages.Public;

public partial class VisitorChat : LiveChatComponentBase, IAsyncDisposable
{
    private static readonly TimeSpan AiResponsePollDelay = TimeSpan.FromMilliseconds(1200);
    private static readonly TimeSpan PresenceRefreshInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan OperatorTypingLifetime = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan VisitorTypingThrottle = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan HubFallbackPollInterval = TimeSpan.FromSeconds(3);
    private const string VisitorSessionStorageKeyPrefix = "SufiChain.SufiPlatform.SufiWorks.LiveChat.VisitorSession";
    private const int DefaultMaxFilesPerMessage = 10;
    private const int DefaultMaxVoiceRecordingSeconds = 120;

    private static class LoadingKeys
    {
        public const string Init = "init";
        public const string Poll = "poll";
        public const string Send = "send";
    }

    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;
    [Inject] protected IChatHubClientService HubClientService { get; set; } = default!;
    [Inject] protected ILocalStorageService LocalStorage { get; set; } = default!;
    [Inject] protected IJSRuntime EmbedJs { get; set; } = default!;

    private ILiveChatVisitorAppService VisitorAppService => LazyGetRequiredService(ref _visitorAppService);
    private ILiveChatVisitorAppService? _visitorAppService;

    private IChatComposerCapabilitiesAppService ComposerCapabilitiesAppService =>
        LazyGetRequiredService(ref _composerCapabilitiesAppService);
    private IChatComposerCapabilitiesAppService? _composerCapabilitiesAppService;

    private IHooshvareContextUsageAppService HooshvareContextUsageAppService =>
        LazyGetRequiredService(ref _hooshvareContextUsageAppService);
    private IHooshvareContextUsageAppService? _hooshvareContextUsageAppService;

    private ILiveChatCrmInvitationBridgeAppService? OnboardingBridge => LazyGetService(ref _onboardingBridge);
    private ILiveChatCrmInvitationBridgeAppService? _onboardingBridge;

    private ICaptchaAppService CaptchaAppService => LazyGetRequiredService(ref _captchaAppService);
    private ICaptchaAppService? _captchaAppService;

    private IContactOnboardingOtpAppService? OnboardingOtp => LazyGetService(ref _onboardingOtp);
    private IContactOnboardingOtpAppService? _onboardingOtp;

    private ITicketIntakeAppService? TicketIntakeService => LazyGetService(ref _ticketIntakeService);
    private ITicketIntakeAppService? _ticketIntakeService;

    private readonly ChatMessengerState _messengerState = new();
    private LiveChatVisitorInboxDto? _inbox;
    private LiveChatVisitorSessionDto? _session;
    private LiveChatVisitorAgentDto _agent = new();
    private string _embedToken = string.Empty;
    private string _invitationToken = string.Empty;
    private LiveChatCrmInvitationContextDto? _invitationContext;
    private Guid? _contactId;
    private bool _invitationInvalid;
    private string? _captchaChallengeId;
    private string? _captchaAnswer;
    private string? _captchaToken;
    private int _captchaResetVersion;
    private bool _captchaBusy;
    private bool _captchaAccepted;
    private string? _captchaMessage;
    private bool _onboardingCaptchaRequired = true;
    private bool _inboxLoadFailed;
    private string _contactFirstName = string.Empty;
    private string _contactSurname = string.Empty;
    private string _contactPhone = string.Empty;
    private string? _contactFormError;
    private string? _chosenLanguage;
    private readonly List<LiveChatIntakeAnswerInput> _intakeAnswers = new();
    private LiveChatIntakeQuestionDto? _intakeQuestion;
    private bool _intakeComplete;
    private string _intakeText = string.Empty;
    private string? _intakeError;
    private bool _ticketIntakeRequired;
    private bool _ticketIntakeComplete = true;
    private Guid? _ticketIntakeDraftId;
    private TicketIntakeProgressDto? _ticketIntake;
    private string _ticketIntakeText = string.Empty;
    private string? _ticketIntakeError;
    private string _statusText = string.Empty;
    private string? _anonymousVisitorId;
    private bool _showPostCloseRating;
    private Guid? _ratingChatSessionId;
    private int _ratingValue = 5;
    private string _ratingComment = string.Empty;
    private Guid? _activeHubSessionId;
    private ChatHubSessionSubscription? _hubSubscription;
    private CancellationTokenSource? _aiResponsePollCts;
    private CancellationTokenSource? _presencePollCts;
    private CancellationTokenSource? _hubFallbackPollCts;
    private bool _storedSessionRestoreCompleted;
    private bool _invitationAutoStartAttempted;
    private bool _currentSessionPersisted;
    private bool _presencePollingStarted;
    private HooshvareContextUsageDto? _hooshvareContextUsage;
    private RenderFragment? _composerToolbar;
    private Guid? _modelConfigurationId;

    private bool HideVisitorEmoji => _inbox is not { AllowComposerEmoji: true };

    private bool HideVisitorVoice => _inbox is not { AllowComposerAudio: true };

    private bool HideVisitorAttachments => _inbox is not { AllowComposerAttachment: true };

    private RenderFragment? ComposerToolbarFragment => _composerToolbar;

    private bool RequiresContactForm =>
        _inbox is { RequireContactBeforeChat: true } &&
        string.IsNullOrWhiteSpace(_invitationToken) &&
        !_contactId.HasValue;

    private bool ContactFieldsReady() =>
        !string.IsNullOrWhiteSpace(_contactFirstName) &&
        !string.IsNullOrWhiteSpace(_contactSurname) &&
        !string.IsNullOrWhiteSpace(_contactPhone);

    private bool RequiresLanguageStep =>
        _inbox is { LanguageStepEnabled: true } &&
        string.IsNullOrWhiteSpace(_chosenLanguage);

    private bool RequiresIntakeStep =>
        _inbox?.IntakeFormDefinitionId is Guid formId &&
        formId != Guid.Empty &&
        !_intakeComplete;

    private bool RequiresTicketIntake => _ticketIntakeRequired && !_ticketIntakeComplete;

    private string VisitorLanguage =>
        string.IsNullOrWhiteSpace(_chosenLanguage)
            ? CultureInfo.CurrentUICulture.Name
            : _chosenLanguage;

    private string? VisitorTextDirection => _chosenLanguage switch
    {
        "fa" or "ar" => "rtl",
        "en" or "es" => "ltr",
        _ => null
    };

    private string LanguageLabel(string code) => code switch
    {
        "fa" => L["LiveChat:LanguageFa"].Value,
        "en" => L["LiveChat:LanguageEn"].Value,
        "ar" => L["LiveChat:LanguageAr"].Value,
        "es" => L["LiveChat:LanguageEs"].Value,
        _ => code
    };

    private bool IsVisitorLanguage(string code) =>
        VisitorLanguage.StartsWith(code, StringComparison.OrdinalIgnoreCase);

    private IReadOnlyList<string> VisitorPickerLanguages =>
        LiveChatConsts.VisitorPickerLanguages;

    private string ContactFormTitleText => ResolveContactCopy(_inbox?.ContactFormTitle, "LiveChat:ContactFormTitle");

    /// <summary>True when the page runs inside the host-page widget iframe (#464).</summary>
    private bool IsEmbedded => !string.IsNullOrWhiteSpace(_embedToken);

    /// <summary>Embed palette, then inbox brand, as CSS variables on the shell root.</summary>
    private string? BrandStyle => SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes.LiveChatBrandColor
        .BuildCssVariables(
            LiveChatEmbedTheme.ParsePalette(NavigationManager.Uri),
            _inbox?.PrimaryColor,
            _inbox?.TextColor);

    private string BrandClass => BrandStyle is null ? string.Empty : "livechat-visitor-shell--branded";

    /// <summary>
    /// Show while the resolved human agent is offline, including inside an open session.
    /// An AI agent never shows this note.
    /// </summary>
    private bool ShowOfflineNote =>
        !_agent.IsAi
        && TeamPresence() == LiveChatOperatorPresenceStatus.Offline
        && CurrentAvailability.OfflineNote;

    private LiveChatVisitorAvailability CurrentAvailability =>
        LiveChatVisitorAvailability.Decide(
            genuineAiTurn: _session is null
                ? InboxStartsWithAi
                : _session.HandoffMode == (int)HandoffMode.Ai,
            teamIsOnline: TeamPresence() == LiveChatOperatorPresenceStatus.Online,
            teamIsOffline: TeamPresence() == LiveChatOperatorPresenceStatus.Offline,
            hasResolvedAgent: HasResolvedAgent);

    private bool _operatorTyping;
    private int _operatorTypingVersion;
    private bool _visitorTypingSent;
    private DateTime _lastVisitorTypingSentUtc = DateTime.MinValue;

    private const string EmbedModulePath = "./_content/SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor/js/livechat-embed.js";
    private IJSObjectReference? _embedModule;
    private bool _hostReadySent;

    private async Task<IJSObjectReference?> GetEmbedModuleAsync()
    {
        try
        {
            _embedModule ??= await EmbedJs.InvokeAsync<IJSObjectReference>("import", EmbedModulePath);
        }
        catch (JSException)
        {
            _embedModule = null;
        }
        catch (JSDisconnectedException)
        {
            _embedModule = null;
        }

        return _embedModule;
    }

    /// <summary>Tells the host-page widget the chat rendered so it hides its loader and its own header.</summary>
    private async Task NotifyHostReadyAsync()
    {
        if (_hostReadySent || !IsEmbedded)
        {
            return;
        }

        _hostReadySent = true;
        var module = await GetEmbedModuleAsync();
        if (module is not null)
        {
            try
            {
                await module.InvokeVoidAsync("notifyReady");
            }
            catch (JSDisconnectedException)
            {
            }
        }
    }

    private bool _chatExpanded;
    private bool _expandChromeBound;
    private DotNetObjectReference<VisitorChat>? _expandRef;

    private string ExpandChatLabel => _chatExpanded
        ? L["LiveChat:CollapseChat"]
        : L["LiveChat:ExpandChat"];

    private async Task OnChatExpandedChanged(bool expanded)
    {
        _chatExpanded = expanded;
        await ApplyChatExpandedAsync();
    }

    private async Task ApplyChatExpandedAsync()
    {
        var module = await GetEmbedModuleAsync();
        if (module is null)
        {
            return;
        }

        try
        {
            await module.InvokeVoidAsync("setChatExpanded", _chatExpanded);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (JSException)
        {
        }
    }

    /// <summary>Escape, or the browser leaving fullscreen, returns the chat to its embedded size.</summary>
    [JSInvokable]
    public async Task CollapseChatFromHost()
    {
        if (!_chatExpanded)
        {
            return;
        }

        _chatExpanded = false;
        await ApplyChatExpandedAsync();
        await InvokeAsync(StateHasChanged);
    }

    private async Task BindChatChromeAsync()
    {
        if (_expandChromeBound || !IsInteractive)
        {
            return;
        }

        _expandChromeBound = true;
        var module = await GetEmbedModuleAsync();
        if (module is null)
        {
            return;
        }

        _expandRef = DotNetObjectReference.Create(this);
        try
        {
            await module.InvokeVoidAsync("bindChatChrome", _expandRef);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (JSException)
        {
        }
    }

    private async Task RequestHostCloseAsync()
    {
        var module = await GetEmbedModuleAsync();
        if (module is not null)
        {
            try
            {
                await module.InvokeVoidAsync("requestClose");
            }
            catch (JSDisconnectedException)
            {
            }
        }
    }

    private string ContactFormHintText => ResolveContactCopy(_inbox?.ContactFormHint, "LiveChat:ContactFormHint");

    private string ResolveContactCopy(string? value, string fallbackKey) =>
        string.IsNullOrWhiteSpace(value) ? L[fallbackKey].Value : value;

    private bool InboxStartsWithAi =>
        _inbox is { AiEnabled: true } &&
        _inbox.InitialHandoffMode == (int)LiveChatInitialHandoffMode.StartWithAi;

    private bool HasResolvedAgent =>
        _agent.IsAi || !string.IsNullOrWhiteSpace(_agent.DisplayName);

    private bool ShowOnboardingCaptcha =>
        _session is not null &&
        !string.IsNullOrWhiteSpace(_invitationToken) &&
        _invitationContext is { IsOnboarded: false } &&
        _onboardingCaptchaRequired &&
        OnboardingOtp != null;

    protected override async Task OnInitializedAsync()
    {
        HubClientService.MessageReceived += OnHubMessageReceivedAsync;
        HubClientService.SessionUpdated += OnHubSessionUpdatedAsync;
        HubClientService.TypingChanged += OnOperatorTypingAsync;
        _hubSubscription = new ChatHubSessionSubscription(HubClientService, () => InvokeAsync(PollAsync));

        _embedToken = Query("embedToken");
        _invitationToken = Query("invitation");

        await ExecuteWithLoadingAsync(async () =>
        {

            // Validate the CRM invitation independently so a revoked/expired/unknown
            // invitation never masks the inbox (which only depends on the embed token).
            if (!string.IsNullOrWhiteSpace(_invitationToken) && OnboardingBridge != null)
            {
                try
                {
                    _invitationContext = await OnboardingBridge.ValidateInvitationAsync(_invitationToken);
                    _statusText = string.Format(L["LiveChat:WelcomeContact"].Value, _invitationContext.DisplayName);
                    await LoadOnboardingCaptchaRequirementAsync();
                }
                catch (BusinessException)
                {
                    _invitationInvalid = true;
                    _invitationToken = string.Empty;
                    _invitationContext = null;
                    _statusText = L["LiveChat:InvitationInvalid"].Value;
                }
            }

            try
            {
                _inbox = await VisitorAppService.ResolveInboxAsync(_embedToken);
                if (!_invitationInvalid)
                {
                    _statusText = string.IsNullOrWhiteSpace(_statusText)
                        ? (_inbox.WelcomeMessage ?? string.Empty)
                        : _statusText;
                }
                ApplyInboxAgent();
                ApplyResolvedInboxState();
                if (!RequiresLanguageStep)
                {
                    await RefreshTicketIntakeAsync();
                    if (!RequiresTicketIntake)
                    {
                        await RefreshIntakeAsync();
                    }
                }

                // localStorage requires an interactive circuit; restore/start run in OnAfterRenderAsync.
            }
            catch (BusinessException ex) when (ex.Code == LiveChatErrorCodes.InboxNotFound)
            {
                _inbox = null;
                _inboxLoadFailed = true;
                _statusText = L["LiveChat:ChatUnavailable"].Value;
            }
        }, LoadingKeys.Init);
    }

    private async Task LoadOnboardingCaptchaRequirementAsync()
    {
        try
        {
            var options = await CaptchaAppService.GetOptionsAsync();
            _onboardingCaptchaRequired = options.IsEnabled && options.RequiredOnOtpSend;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Could not read captcha options for live chat onboarding.");
            _onboardingCaptchaRequired = true;
        }
    }

    private async Task SubmitOnboardingCaptchaAsync()
    {
        if (_captchaBusy || _captchaAccepted || string.IsNullOrWhiteSpace(_invitationToken))
        {
            return;
        }

        var service = OnboardingOtp;
        if (service == null)
        {
            _onboardingCaptchaRequired = false;
            return;
        }

        _captchaBusy = true;
        _captchaMessage = null;
        try
        {
            await service.SubmitCaptchaAsync(new SubmitOnboardingCaptchaInput
            {
                InvitationToken = _invitationToken,
                CaptchaChallengeId = _captchaChallengeId,
                CaptchaAnswer = _captchaAnswer,
                CaptchaToken = _captchaToken
            });
            _captchaAccepted = true;
            _captchaMessage = L["LiveChat:OnboardingCaptchaAccepted"].Value;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Onboarding captcha was rejected.");
            _captchaMessage = L["LiveChat:OnboardingCaptchaFailed"].Value;
            _captchaResetVersion++;
            _captchaAnswer = null;
            _captchaToken = null;
        }
        finally
        {
            _captchaBusy = false;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (IsInteractive)
        {
            await BindChatChromeAsync();
            await NotifyHostReadyAsync();
        }

        if (!IsInteractive || _inbox is null)
        {
            return;
        }

        if (!_storedSessionRestoreCompleted && _session is null)
        {
            if (await TryRestoreStoredSessionAsync())
            {
                await InvokeAsync(StateHasChanged);
                return;
            }
        }

        // Invitation auto-start must run once. ExecuteWithLoadingAsync swallows BusinessException
        // (e.g. Chat usage limits from LiveChatSessionStarter.EnsureUsageAllowed), so without this
        // guard a failed start leaves _session null and OnAfterRender retries forever.
        if (_invitationContext != null &&
            _session is null &&
            _storedSessionRestoreCompleted &&
            !_invitationAutoStartAttempted &&
            !RequiresLanguageStep &&
            !RequiresTicketIntake &&
            !RequiresIntakeStep &&
            !IsOperationLoading(LoadingKeys.Init))
        {
            _invitationAutoStartAttempted = true;
            await StartSessionAsync();
            await InvokeAsync(StateHasChanged);
            return;
        }

        if (_session is not null && !_currentSessionPersisted)
        {
            await PersistCurrentSessionAsync();
        }

        if (!_presencePollingStarted && _inbox is not null)
        {
            _presencePollingStarted = true;
            StartPresencePolling();
        }
    }

    private async Task SubmitContactAndStartAsync()
    {
        _contactFormError = null;
        if (string.IsNullOrWhiteSpace(_contactFirstName) ||
            string.IsNullOrWhiteSpace(_contactSurname) ||
            string.IsNullOrWhiteSpace(_contactPhone))
        {
            _contactFormError = L["LiveChat:ContactFormRequired"].Value;
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            _contactFirstName = _contactFirstName.Trim();
            _contactSurname = _contactSurname.Trim();
            _contactPhone = _contactPhone.Trim();
            await RefreshTicketIntakeAsync();
            if (RequiresTicketIntake)
            {
                return;
            }

            if (RequiresIntakeStep)
            {
                await RefreshIntakeAsync();
                return;
            }

            await StartSessionInternalAsync($"{_contactFirstName} {_contactSurname}".Trim());
        }, LoadingKeys.Init);
        await JoinHubSessionAsync();
    }

    private async Task ChooseLanguageAsync(string language)
    {
        _chosenLanguage = language;
        try
        {
            var culture = CultureInfo.GetCultureInfo(language);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }
        catch (CultureNotFoundException)
        {
            // An unknown code still travels with the session. The page keeps its current culture.
        }

        await RefreshTicketIntakeAsync();
        if (!RequiresTicketIntake)
        {
            await RefreshIntakeAsync();
        }
    }

    private Task SubmitTicketIntakeOptionAsync(string optionValue) => SubmitTicketIntakeAnswerAsync(optionValue, custom: false);

    private Task SubmitTicketIntakeTextAsync() => SubmitTicketIntakeAnswerAsync(null, custom: true);

    private async Task SubmitTicketIntakeAnswerAsync(string? optionValue, bool custom)
    {
        if (_ticketIntake?.DraftId is not Guid draftId || string.IsNullOrWhiteSpace(_ticketIntake.StepKey))
        {
            return;
        }

        var text = custom ? _ticketIntakeText : null;
        if (string.IsNullOrWhiteSpace(optionValue) && string.IsNullOrWhiteSpace(text))
        {
            _ticketIntakeError = L["LiveChat:IntakeRequired"].Value;
            return;
        }

        var intake = TicketIntakeService;
        if (intake == null)
        {
            return;
        }

        try
        {
            var progress = await intake.AnswerAsync(new AnswerTicketIntakeInput
            {
                DraftId = draftId,
                AnonymousVisitorId = _anonymousVisitorId,
                StepKey = _ticketIntake.StepKey,
                FieldKey = _ticketIntake.FieldKey,
                SelectedValue = optionValue,
                Text = text,
                IsCustomAnswer = custom && _ticketIntake.Options.Count > 0
            });
            _ticketIntakeText = string.Empty;
            ApplyTicketIntake(progress);
            if (!RequiresTicketIntake && RequiresIntakeStep)
            {
                await RefreshIntakeAsync();
            }
        }
        catch (BusinessException ex)
        {
            _ticketIntakeError = ResolveBusinessExceptionMessage(ex);
        }
    }

    private async Task RefreshTicketIntakeAsync()
    {
        _ticketIntakeRequired = false;
        _ticketIntakeComplete = true;
        _ticketIntake = null;
        _ticketIntakeDraftId = null;
        if (_inbox?.ProjectId is not Guid projectId || projectId == Guid.Empty)
        {
            return;
        }

        var intake = TicketIntakeService;
        if (intake == null)
        {
            return;
        }

        _anonymousVisitorId = ResolveAnonymousVisitorId();
        try
        {
            var progress = await intake.StartAsync(new StartTicketIntakeInput
            {
                ProjectId = projectId,
                AnonymousVisitorId = _anonymousVisitorId
            });
            ApplyTicketIntake(progress);
        }
        catch (BusinessException ex) when (ex.Code == TicketingErrorCodes.IntakeProjectNotFound)
        {
            _ticketIntakeRequired = false;
            _ticketIntakeComplete = true;
            _ticketIntakeError = null;
        }
        catch (BusinessException ex)
        {
            _ticketIntakeRequired = true;
            _ticketIntakeComplete = false;
            _ticketIntakeError = ResolveBusinessExceptionMessage(ex);
        }
    }

    private void ApplyTicketIntake(TicketIntakeProgressDto progress)
    {
        _ticketIntakeError = null;
        _ticketIntakeRequired = progress.IsActive;
        _ticketIntakeComplete = !progress.IsActive || progress.IsComplete;
        _ticketIntakeDraftId = progress.IsActive ? progress.DraftId : null;
        _ticketIntake = _ticketIntakeComplete ? null : progress;
        if (_ticketIntakeComplete &&
            progress.FormDefinitionId is Guid formId &&
            formId != Guid.Empty &&
            _inbox?.IntakeFormDefinitionId == formId)
        {
            _intakeComplete = true;
            _intakeQuestion = null;
        }
    }

    private Task SubmitIntakeOptionAsync(string optionKey) => SubmitIntakeAnswerAsync(optionKey, custom: false);

    private Task SubmitIntakeTextAsync() => SubmitIntakeAnswerAsync(null, custom: true);

    private async Task SubmitIntakeAnswerAsync(string? optionKey, bool custom)
    {
        if (_intakeQuestion == null)
        {
            return;
        }

        var text = custom ? _intakeText : null;
        if (_intakeQuestion.IsRequired && string.IsNullOrWhiteSpace(optionKey) && string.IsNullOrWhiteSpace(text))
        {
            _intakeError = L["LiveChat:IntakeRequired"].Value;
            return;
        }

        _intakeAnswers.Add(new LiveChatIntakeAnswerInput
        {
            FieldKey = _intakeQuestion.FieldKey,
            Text = text,
            SelectedOptionKey = optionKey,
            IsCustomAnswer = custom && _intakeQuestion.Options.Count > 0
        });
        _intakeError = null;
        _intakeText = string.Empty;
        if (!await RefreshIntakeAsync())
        {
            _intakeAnswers.RemoveAt(_intakeAnswers.Count - 1);
        }
    }

    private async Task<bool> RefreshIntakeAsync()
    {
        if (_inbox?.IntakeFormDefinitionId is not Guid formId || formId == Guid.Empty)
        {
            _intakeComplete = true;
            _intakeQuestion = null;
            return true;
        }

        try
        {
            var progress = await VisitorAppService.GetIntakeProgressAsync(new LiveChatIntakeProgressInput
            {
                EmbedToken = _embedToken,
                Answers = _intakeAnswers.ToList()
            });
            _intakeComplete = progress.IsComplete;
            _intakeQuestion = progress.Question;
            _intakeError = null;
            return true;
        }
        catch (BusinessException ex)
        {
            _intakeError = ResolveBusinessExceptionMessage(ex);
            return false;
        }
    }

    private readonly VisitorSessionStartGate _sessionStart = new();

    private Task StartSessionAsync() => _sessionStart.RunAsync(StartSessionCoreAsync);

    private async Task StartSessionCoreAsync()
    {
        await ExecuteWithLoadingAsync(
            () => StartSessionInternalAsync(_invitationContext?.DisplayName),
            LoadingKeys.Init);
        await JoinHubSessionAsync();
    }

    private async Task StartSessionInternalAsync(string? visitorDisplayName)
    {
        if (_session is not null)
        {
            return;
        }

        if (RequiresLanguageStep || RequiresTicketIntake || RequiresIntakeStep)
        {
            return;
        }

        if (RequiresContactForm && !ContactFieldsReady())
        {
            return;
        }

        try
        {
            _anonymousVisitorId = ResolveAnonymousVisitorId();
            _session = await VisitorAppService.StartSessionAsync(new StartVisitorSessionInput
            {
                EmbedToken = _embedToken,
                AnonymousVisitorId = _anonymousVisitorId,
                InvitationToken = string.IsNullOrWhiteSpace(_invitationToken) ? null : _invitationToken,
                VisitorDisplayName = visitorDisplayName,
                ContactId = _contactId,
                FirstName = ContactFieldsReady() ? _contactFirstName : null,
                Surname = ContactFieldsReady() ? _contactSurname : null,
                PhoneNumber = ContactFieldsReady() ? _contactPhone : null,
                TicketIntakeDraftId = _ticketIntakeDraftId,
                // The language step wins. Otherwise keep the widget culture (#386).
                Culture = _chosenLanguage ?? CultureInfo.CurrentUICulture.Name,
                IntakeAnswers = _intakeAnswers.ToList()
            });

            if (!string.IsNullOrWhiteSpace(_session.AnonymousVisitorId))
            {
                _anonymousVisitorId = _session.AnonymousVisitorId;
            }

            if (_session.ContactId is Guid contactId && contactId != Guid.Empty)
            {
                _contactId = contactId;
            }

            _statusText = _session.InitialMessage ?? string.Empty;
            ApplyAgent(_session.Agent);
            ApplySessionState();
            await RefreshVisitorComposerCapabilitiesAsync();
            await PersistCurrentSessionAsync();
            await PollAsync();
            BeginAiOpeningWaitIfNeeded();
        }
        catch (BusinessException ex)
        {
            // Keep a visible status after the error dialog is dismissed; rethrow so
            // ExecuteWithLoadingAsync → HandleErrorAsync still informs the user once.
            _statusText = ResolveBusinessExceptionMessage(ex);
            throw;
        }
    }

    protected override async Task HandleErrorAsync(Exception exception)
    {
        var presentation = ChatClientError.Present(exception, VisitorErrorLocalizer());
        if (presentation.LogException)
        {
            Logger.LogError(
                exception,
                "Live chat visitor request failed. CorrelationId={CorrelationId}",
                presentation.CorrelationId);
        }

        await Message.ErrorAsync(presentation.Message);
    }

    private string ResolveBusinessExceptionMessage(BusinessException exception)
    {
        return ChatClientError.Present(exception, VisitorErrorLocalizer()).Message;
    }

    private ChatClientError.TryLocalize VisitorErrorLocalizer()
    {
        var localizer = ChatClientError.Combine(L, StringLocalizerFactory.Create(typeof(ChatResource)));
        return (key, arguments, out value) =>
        {
            if (key == ChatClientError.UnexpectedError &&
                localizer("LiveChat:UnexpectedError", arguments, out value))
            {
                return true;
            }

            return localizer(key, arguments, out value);
        };
    }

    private bool _requestingHuman;

    private async Task RequestHumanAsync()
    {
        if (_session is null || _requestingHuman || _session.HandoffMode != (int)HandoffMode.Ai)
        {
            return;
        }

        _requestingHuman = true;
        try
        {
            await VisitorAppService.RequestHumanAsync(new RequestHumanInput
            {
                EmbedToken = _embedToken,
                ChatSessionId = _session.ChatSessionId,
                AnonymousVisitorId = _anonymousVisitorId
            });
            await PollAsync();
        }
        finally
        {
            _requestingHuman = false;
        }
    }

    private async Task SendAsync(ChatComposerSendRequest request)
    {
        if (_session is null)
        {
            await StartSessionAsync();
        }

        var hasContent = !string.IsNullOrWhiteSpace(request.Body) ||
                         request.AttachmentFileIds.Count > 0 ||
                         request.Metadata != null;

        if (!hasContent)
        {
            return;
        }

        if (_session is null)
        {
            throw new UserFriendlyException(L["LiveChat:SessionNotFound"]);
        }

        try
        {
            _messengerState.IsSendingMessage = true;
            _messengerState.NotifyStateChanged();

            Logger.LogDebug(
                "LiveChat visitor UI sending message. ChatSessionId={ChatSessionId}, BodyLength={BodyLength}, AttachmentCount={AttachmentCount}, HasMetadata={HasMetadata}, HandoffMode={HandoffMode}",
                _session.ChatSessionId,
                request.Body?.Length ?? 0,
                request.AttachmentFileIds.Count,
                request.Metadata != null,
                _session.HandoffMode);

            var sent = await VisitorAppService.SendVisitorMessageAsync(new SendVisitorMessageInput
            {
                ChatSessionId = _session.ChatSessionId,
                Body = request.Body,
                AnonymousVisitorId = _anonymousVisitorId,
                Metadata = request.Metadata,
                AttachmentFileIds = request.AttachmentFileIds
            });

            if (sent.Id != Guid.Empty)
            {
                AppendMessengerMessage(ToMessengerMessage(sent));
            }

            _messengerState.ClearDraft();
            StartAiResponseWaitIfNeeded();
            await PersistCurrentSessionAsync();
            await PollAsync();
            StartAiResponseFollowUpPolling();
        }
        finally
        {
            _messengerState.IsSendingMessage = false;
            _messengerState.NotifyStateChanged();
        }
    }

    private static ChatMessageDto ToMessengerMessage(LiveChatVisitorMessageDto message)
    {
        var copy = new ChatMessageDto
        {
            Id = message.Id,
            SessionId = message.SessionId,
            Body = message.Body,
            SenderKind = message.SenderKind,
            AnonymousVisitorId = message.AnonymousVisitorId,
            CreationTime = message.CreationTime,
            AttachmentFileIds = message.AttachmentFileIds ?? []
        };

        if (message.ExtraProperties != null)
        {
            foreach (var pair in message.ExtraProperties)
            {
                copy.ExtraProperties[pair.Key] = pair.Value;
            }
        }

        return copy;
    }

    private string? VisibleStaticWelcome =>
        _session is null
            ? null
            : LiveChatStaticWelcome.VisibleText(_inbox?.WelcomeMessage, _messengerState.Messages);

    private string? TimelineEmptyText => VisibleStaticWelcome is null ? null : "\u00a0";

    private void AppendMessengerMessage(ChatMessageDto message)
    {
        if (_messengerState.Messages.All(item => item.Id != message.Id))
        {
            _messengerState.Messages.Add(message);
            _messengerState.NotifyStateChanged();
        }
    }

    /// <summary>
    /// Apply a poll snapshot without dropping a just-sent local message that the poll
    /// has not caught up to yet (#386 immediate render).
    /// </summary>
    private void MergeTranscriptMessages(IEnumerable<ChatMessageDto> incoming)
    {
        var polled = (incoming as IList<ChatMessageDto> ?? incoming.ToList())
            .Where(message => !message.IsInternal)
            .ToList();
        if (polled.Count == 0 && _messengerState.Messages.Count == 0)
        {
            return;
        }

        var byId = polled.ToDictionary(message => message.Id);
        foreach (var local in _messengerState.Messages)
        {
            if (local.IsInternal)
            {
                continue;
            }

            byId.TryAdd(local.Id, local);
        }

        _messengerState.Messages = byId.Values
            .OrderBy(message => message.CreationTime)
            .ThenBy(message => message.Id)
            .ToList();
    }

    private async Task PollAsync()
    {
        if (_session is null)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                _messengerState.IsLoadingMessages = true;
                _messengerState.NotifyStateChanged();

                var transcript = await VisitorAppService.GetVisitorTranscriptAsync(
                    _session.ChatSessionId,
                    _anonymousVisitorId);
                if (transcript.IsClosed)
                {
                    Logger.LogDebug(
                        "LiveChat visitor UI poll detected closed session. ChatSessionId={ChatSessionId}",
                        _session.ChatSessionId);
                    await HandleSessionClosedAsync();
                    return;
                }

                _session.HandoffMode = transcript.HandoffMode;
                MergeTranscriptMessages(transcript.Messages.Select(ToMessengerMessage));
                ApplyAgent(transcript.Agent);
                ApplySessionState();
                StartAiResponseWaitIfNeeded();
                CompleteAiResponseWaitIfReplyArrived("poll");

                Logger.LogDebug(
                    "LiveChat visitor UI transcript poll completed. ChatSessionId={ChatSessionId}, MessageCount={MessageCount}, HandoffMode={HandoffMode}, IsWaitingForAi={IsWaitingForAi}, HasAssistantAfterVisitor={HasAssistantAfterVisitor}",
                    _session.ChatSessionId,
                    _messengerState.Messages.Count,
                    _session.HandoffMode,
                    _messengerState.IsWaitingForAiResponse,
                    HasAssistantReplyAfterLastVisitorMessage());
            }
            catch (BusinessException ex) when (ex.Code == LiveChatErrorCodes.SessionNotFound)
            {
                // Stale localStorage ids (DB wipe / soft-delete / expired profile) must not
                // keep being restored: ExecuteWithLoadingAsync swallows exceptions, so clear here.
                Logger.LogDebug(
                    "LiveChat visitor UI poll found no session profile. Clearing stored session. ChatSessionId={ChatSessionId}",
                    _session.ChatSessionId);
                await HandleStaleSessionAsync();
            }
            finally
            {
                _messengerState.IsLoadingMessages = false;
                _messengerState.NotifyStateChanged();
            }
        }, LoadingKeys.Poll);
    }

    private string Query(string key)
    {
        var query = NavigationManager.ToAbsoluteUri(NavigationManager.Uri).Query;
        var parsed = HttpUtility.ParseQueryString(query);
        return parsed[key] ?? string.Empty;
    }

    private void ApplyInboxAgent(LiveChatVisitorAgentDto? agent = null)
    {
        var genuineAi = _session is null
            ? InboxStartsWithAi
            : _session.HandoffMode == (int)HandoffMode.Ai;
        if (InboxStartsWithAi && genuineAi)
        {
            ApplyAgent(CreateAiVisitorAgent(agent ?? _inbox?.Agent));
            return;
        }

        ApplyAgent(agent ?? _inbox?.Agent);
    }

    private LiveChatVisitorAgentDto CreateAiVisitorAgent(LiveChatVisitorAgentDto? source = null)
    {
        var displayName = source is { IsAi: true } && !string.IsNullOrWhiteSpace(source.DisplayName)
            ? source.DisplayName
            : L["LiveChat:Sender:Assistant"].Value;

        return new LiveChatVisitorAgentDto
        {
            DisplayName = displayName,
            PresenceStatus = (int)LiveChatOperatorPresenceStatus.Online,
            IsAssignedOperator = false,
            IsAi = true
        };
    }

    private void ApplyAgent(LiveChatVisitorAgentDto? agent)
    {
        var genuineAi = _session is null
            ? InboxStartsWithAi
            : _session.HandoffMode == (int)HandoffMode.Ai;
        if (agent is { IsAi: true } && genuineAi)
        {
            _agent = CreateAiVisitorAgent(agent);
            return;
        }

        if (agent is { IsAi: true })
        {
            agent = _inbox?.Agent;
        }

        _agent = agent ?? new LiveChatVisitorAgentDto
        {
            DisplayName = L["LiveChat:SupportTeam"].Value,
            PresenceStatus = (int)LiveChatOperatorPresenceStatus.Offline
        };

        if (string.IsNullOrWhiteSpace(_agent.DisplayName))
        {
            _agent.DisplayName = L["LiveChat:SupportTeam"].Value;
        }
    }

    private string GetAgentTitle() =>
        string.IsNullOrWhiteSpace(_agent.DisplayName)
            ? L["LiveChat"].Value
            : _agent.DisplayName;

    private LiveChatOperatorPresenceStatus TeamPresence()
    {
        var source = _agent.IsAi ? _inbox?.Agent : _agent;
        if (source is null || source.IsAi)
        {
            return LiveChatOperatorPresenceStatus.Offline;
        }

        var status = source.PresenceStatus;
        return Enum.IsDefined(typeof(LiveChatOperatorPresenceStatus), status)
            ? (LiveChatOperatorPresenceStatus)status
            : LiveChatOperatorPresenceStatus.Offline;
    }

    private LiveChatOperatorPresenceStatus GetPresenceStatus()
    {
        if (CurrentAvailability.OnlineBadge)
        {
            return LiveChatOperatorPresenceStatus.Online;
        }

        return TeamPresence();
    }

    private string GetPresenceLabel() => GetPresenceStatus() switch
    {
        LiveChatOperatorPresenceStatus.Online => L["LiveChat:Online"].Value,
        LiveChatOperatorPresenceStatus.Away => L["LiveChat:Away"].Value,
        LiveChatOperatorPresenceStatus.Busy => L["LiveChat:Busy"].Value,
        _ => L["LiveChat:Offline"].Value
    };

    private string GetPresenceCssClass() => GetPresenceStatus() switch
    {
        LiveChatOperatorPresenceStatus.Online => "online",
        LiveChatOperatorPresenceStatus.Away => "away",
        LiveChatOperatorPresenceStatus.Busy => "busy",
        _ => "offline"
    };

    private SbColor GetPresenceBadgeColor() => GetPresenceStatus() switch
    {
        LiveChatOperatorPresenceStatus.Online => SbColor.Success,
        LiveChatOperatorPresenceStatus.Away => SbColor.Warning,
        LiveChatOperatorPresenceStatus.Busy => SbColor.Danger,
        _ => SbColor.Muted
    };

    private string GetAgentAvatarClass() =>
        _agent.IsAi
            ? "livechat-visitor-shell__agent-avatar--ai"
            : "livechat-visitor-shell__agent-avatar--human";

    private static string GetAgentInitials(string? displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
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

        return string.Concat(parts[0][0], parts[^1][0]).ToUpperInvariant();
    }

    private Task OnHubMessageReceivedAsync(ChatMessageDto message)
    {
        return InvokeAsync(() =>
        {
            if (_session?.ChatSessionId != message.SessionId)
            {
                return;
            }

            // sufi-chain#548: an internal note is operator-only and must never be rendered to the visitor.
            // The server no longer pushes one to the public session group; this guard means a future server
            // regression still cannot leak a note onto the visitor's screen.
            if (message.IsInternal)
            {
                Logger.LogDebug(
                    "LiveChat visitor UI dropped an internal note. MessageId={MessageId}, ChatSessionId={ChatSessionId}",
                    message.Id,
                    message.SessionId);
                return;
            }

            if (_messengerState.Messages.All(item => item.Id != message.Id))
            {
                _messengerState.Messages.Add(message);
                Logger.LogDebug(
                    "LiveChat visitor UI appended hub message. MessageId={MessageId}, ChatSessionId={ChatSessionId}, SenderKind={SenderKind}, MessageCount={MessageCount}, IsWaitingForAi={IsWaitingForAi}",
                    message.Id,
                    message.SessionId,
                    message.SenderKind,
                    _messengerState.Messages.Count,
                    _messengerState.IsWaitingForAiResponse);
                CompleteAiResponseWaitIfReplyArrived("hub");
                _messengerState.NotifyStateChanged();
                _ = RefreshVisitorContextUsageAsync();
            }

            StateHasChanged();
        });
    }

    private Task OnHubSessionUpdatedAsync(ChatSessionDto session)
    {
        if (_session?.ChatSessionId != session.Id)
        {
            return Task.CompletedTask;
        }

        return InvokeAsync(async () =>
        {
            if (session.Status == ChatSessionStatus.Closed)
            {
                Logger.LogDebug(
                    "LiveChat visitor UI session closed from hub. ChatSessionId={ChatSessionId}",
                    session.Id);
                await HandleSessionClosedAsync();
                return;
            }

            ApplySessionState(session);
            Logger.LogDebug(
                "LiveChat visitor UI session update received. ChatSessionId={ChatSessionId}, Status={Status}, IsWaitingForAi={IsWaitingForAi}",
                session.Id,
                session.Status,
                _messengerState.IsWaitingForAiResponse);

            await PollAsync();
            _messengerState.NotifyStateChanged();
            await InvokeAsync(StateHasChanged);
        });
    }

    /// <summary>
    /// Clears persisted visitor session state when an operator/admin closes the chat,
    /// so a reload of /support/chat?embedToken=... starts fresh instead of restoring a closed id.
    /// </summary>
    private Task HandleSessionClosedAsync()
    {
        _showPostCloseRating = _session != null && (_inbox?.PostCloseRatingEnabled ?? true);
        _ratingChatSessionId = _showPostCloseRating ? _session!.ChatSessionId : null;
        _ratingValue = 5;
        _ratingComment = string.Empty;
        return ClearActiveVisitorSessionAsync(L["LiveChat:SessionClosedSuccess"].Value);
    }

    private void SkipPostCloseRating()
    {
        _showPostCloseRating = false;
        _ratingChatSessionId = null;
    }

    private async Task SubmitPostCloseRatingAsync()
    {
        if (_ratingChatSessionId is not Guid chatSessionId)
        {
            SkipPostCloseRating();
            return;
        }

        await VisitorAppService.SubmitPostCloseRatingAsync(new SubmitVisitorRatingInput
        {
            ChatSessionId = chatSessionId,
            VisitorToken = _anonymousVisitorId,
            Rating = _ratingValue,
            Comment = _ratingComment
        });
        SkipPostCloseRating();
    }

    /// <summary>
    /// Clears a localStorage session whose LiveChat profile no longer exists server-side
    /// (e.g. DB reset) so the visitor can start a new chat without an error loop.
    /// </summary>
    private Task HandleStaleSessionAsync() =>
        ClearActiveVisitorSessionAsync(_inbox?.WelcomeMessage ?? string.Empty);

    private async Task ClearActiveVisitorSessionAsync(string statusText)
    {
        CancelAiResponseFollowUpPolling();
        CancelHubFallbackPolling();
        _messengerState.CompleteAiResponseWait();

        _hubSubscription?.Forget();
        if (_activeHubSessionId.HasValue)
        {
            var hubSessionId = _activeHubSessionId.Value;
            _activeHubSessionId = null;
            try
            {
                await HubClientService.LeaveSessionAsync(hubSessionId);
            }
            catch (Exception exception)
            {
                Logger.LogDebug(
                    exception,
                    "LiveChat visitor UI could not leave hub session after clear. ChatSessionId={ChatSessionId}",
                    hubSessionId);
            }
        }

        await ClearStoredSessionAsync();

        _session = null;
        _currentSessionPersisted = false;
        _storedSessionRestoreCompleted = true;
        _statusText = statusText;
        ApplyInboxAgent();
        ApplyResolvedInboxState();
        await InvokeAsync(StateHasChanged);
    }

    private async Task JoinHubSessionAsync()
    {
        if (_session is null)
        {
            return;
        }

        if (_hubSubscription is null)
        {
            StartHubFallbackPolling();
            return;
        }

        try
        {
            var joined = await _hubSubscription.JoinAsync(_session.ChatSessionId, _anonymousVisitorId);
            _activeHubSessionId = joined ? _session.ChatSessionId : null;
            if (!joined)
            {
                Logger.LogWarning(
                    "LiveChat visitor UI chat hub refused the session join. Transcript polling remains the fallback. ChatSessionId={ChatSessionId}",
                    _session.ChatSessionId);
                StartHubFallbackPolling();
                return;
            }

            CancelHubFallbackPolling();
            Logger.LogDebug(
                "LiveChat visitor UI joined chat hub session. ChatSessionId={ChatSessionId}, AnonymousVisitorIdPresent={AnonymousVisitorIdPresent}",
                _session.ChatSessionId,
                !string.IsNullOrWhiteSpace(_anonymousVisitorId));
        }
        catch (Exception exception)
        {
            _activeHubSessionId = null;
            Logger.LogWarning(
                exception,
                "LiveChat visitor UI could not join chat hub session. Transcript polling remains the fallback. ChatSessionId={ChatSessionId}",
                _session.ChatSessionId);
            StartHubFallbackPolling();
        }
    }

    private void StartHubFallbackPolling()
    {
        if (_hubFallbackPollCts != null || _session is null)
        {
            return;
        }

        _hubFallbackPollCts = new CancellationTokenSource();
        _ = PollHubFallbackAsync(_hubFallbackPollCts.Token);
    }

    private async Task PollHubFallbackAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(HubFallbackPollInterval, cancellationToken);
                if (cancellationToken.IsCancellationRequested || _session is null)
                {
                    return;
                }

                if (ChatHubFallbackPoll.ShouldSkip(
                        _hubSubscription?.IsJoined == true,
                        HubClientService.ConnectionState))
                {
                    continue;
                }

                await InvokeAsync(PollAsync);
            }
            catch (TaskCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                Logger.LogDebug(
                    exception,
                    "LiveChat visitor UI hub-fallback transcript poll failed. ChatSessionId={ChatSessionId}",
                    _session?.ChatSessionId);
            }
        }
    }

    private void CancelHubFallbackPolling()
    {
        var pollCts = Interlocked.Exchange(ref _hubFallbackPollCts, null);
        DisposeCancellationSource(pollCts);
    }

    private void ApplyResolvedInboxState()
    {
        if (_inbox is null)
        {
            return;
        }

        _messengerState.Sessions = new List<ChatSessionListDto>();
        _messengerState.SelectedSessionId = null;
        _messengerState.SelectedSession = null;
        _messengerState.Messages = new List<ChatMessageDto>();
        _messengerState.ComposerCapabilities = BuildAnonymousVisitorComposerCapabilities(hasSession: false);
        RebuildComposerToolbar();
        _messengerState.NotifyStateChanged();
    }

    private void ApplySessionState(ChatSessionDto? backendSession = null)
    {
        if (_session is null || _inbox is null)
        {
            return;
        }

        var listSession = BuildSessionListDto(backendSession);
        _messengerState.Sessions = new List<ChatSessionListDto> { listSession };
        _messengerState.SelectedSessionId = _session.ChatSessionId;
        _messengerState.SelectedSession = backendSession ?? BuildSessionDto();
        // Capabilities are loaded separately — do not overwrite on every poll/hub update.
        _messengerState.ComposerCapabilities ??= BuildAnonymousVisitorComposerCapabilities(hasSession: true);
        RebuildComposerToolbar();
        _messengerState.SelectSession(_session.ChatSessionId);
        _messengerState.NotifyStateChanged();
    }

    /// <summary>
    /// Authenticated visitors still load Chat capability settings, then inbox flags
    /// further restrict or enable emoji / attach / voice for this widget.
    /// </summary>
    private async Task RefreshVisitorComposerCapabilitiesAsync()
    {
        if (_session is null)
        {
            _messengerState.ComposerCapabilities = BuildAnonymousVisitorComposerCapabilities(hasSession: false);
            RebuildComposerToolbar();
            _messengerState.NotifyStateChanged();
            return;
        }

        ChatComposerCapabilitiesDto caps;
        if (!CurrentUser.IsAuthenticated)
        {
            caps = BuildAnonymousVisitorComposerCapabilities(hasSession: true);
        }
        else
        {
            try
            {
                caps = await ComposerCapabilitiesAppService.GetAsync(_session.ChatSessionId);
            }
            catch (Exception exception)
            {
                Logger.LogWarning(
                    exception,
                    "LiveChat visitor UI failed to load composer capabilities. ChatSessionId={ChatSessionId}",
                    _session.ChatSessionId);
                caps = BuildAnonymousVisitorComposerCapabilities(hasSession: true);
            }
        }

        _messengerState.ComposerCapabilities = ApplyInboxComposerCapabilities(caps, hasSession: true);
        RebuildComposerToolbar();
        await RefreshVisitorContextUsageAsync();
        _messengerState.NotifyStateChanged();
    }

    private ChatComposerCapabilitiesDto BuildAnonymousVisitorComposerCapabilities(bool hasSession)
    {
        return ApplyInboxComposerCapabilities(new ChatComposerCapabilitiesDto
        {
            CanUseRichComposer = hasSession,
            CanAttachFiles = false,
            CanShareLocation = false,
            CanRecordVoice = false,
            CanPickFromGallery = false,
            CanUseOperatorHooshvare = false,
            MaxFilesPerMessage = 0,
            MaxVoiceRecordingSeconds = 0,
            AllowedFileTypes = ChatAttachmentAllowedFileTypes.None
        }, hasSession);
    }

    private ChatComposerCapabilitiesDto ApplyInboxComposerCapabilities(ChatComposerCapabilitiesDto caps, bool hasSession)
    {
        var allowEmoji = _inbox?.AllowComposerEmoji ?? true;
        var allowAttach = hasSession && (_inbox?.AllowComposerAttachment ?? false);
        var allowAudio = hasSession && (_inbox?.AllowComposerAudio ?? false);

        caps.CanUseRichComposer = hasSession && (allowEmoji || allowAttach || allowAudio);
        caps.CanAttachFiles = allowAttach;
        caps.CanRecordVoice = allowAudio;
        caps.CanShareLocation = false;
        caps.CanPickFromGallery = false;
        if (allowAttach)
        {
            caps.MaxFilesPerMessage = Math.Max(caps.MaxFilesPerMessage, DefaultMaxFilesPerMessage);
            caps.MaxVoiceRecordingSeconds = Math.Max(caps.MaxVoiceRecordingSeconds, DefaultMaxVoiceRecordingSeconds);
            caps.AllowedFileTypes = ChatAttachmentAllowedFileTypes.All;
        }
        else
        {
            caps.MaxFilesPerMessage = 0;
            caps.AllowedFileTypes = ChatAttachmentAllowedFileTypes.None;
        }

        if (allowAudio)
        {
            caps.MaxVoiceRecordingSeconds = Math.Max(caps.MaxVoiceRecordingSeconds, DefaultMaxVoiceRecordingSeconds);
        }

        return caps;
    }

    private void BeginAiOpeningWaitIfNeeded()
    {
        if (_session is null || (HandoffMode)_session.HandoffMode != HandoffMode.Ai)
        {
            return;
        }

        if (HasAssistantReplyAfterLastVisitorMessage())
        {
            return;
        }

        StartAiResponseWaitIfNeeded();
        StartAiResponseFollowUpPolling();
    }

    private void RebuildComposerToolbar()
    {
        var showModel = _inbox is { AllowComposerModelSelector: true, HooshvareId: Guid hooshvareId, WorkspaceId: Guid workspaceId }
                        && hooshvareId != Guid.Empty
                        && workspaceId != Guid.Empty
                        && _session is not null;
        var showContext = _inbox is { AllowComposerContext: true } && _session is not null;

        if (!showModel && !showContext)
        {
            _composerToolbar = null;
            return;
        }

        var hooshvareIdValue = _inbox?.HooshvareId ?? Guid.Empty;
        var workspaceIdValue = _inbox?.WorkspaceId ?? Guid.Empty;

        _composerToolbar = builder =>
        {
            if (showContext)
            {
                builder.OpenComponent<HooshvareContextUsageToolbar>(0);
                builder.AddAttribute(1, nameof(HooshvareContextUsageToolbar.Usage), _hooshvareContextUsage);
                builder.AddAttribute(2, nameof(HooshvareContextUsageToolbar.UsageChanged),
                    EventCallback.Factory.Create<HooshvareContextUsageDto?>(this, OnVisitorContextUsageChangedAsync));
                builder.CloseComponent();
            }

            if (showModel)
            {
                builder.OpenComponent<HooshvareModelSelector>(10);
                builder.AddAttribute(11, nameof(HooshvareModelSelector.HooshvareId), hooshvareIdValue);
                builder.AddAttribute(12, nameof(HooshvareModelSelector.WorkspaceId), workspaceIdValue);
                builder.AddAttribute(13, nameof(HooshvareModelSelector.AllowUserModelSelection), true);
                builder.AddAttribute(14, nameof(HooshvareModelSelector.SessionId), _session?.ChatSessionId);
                builder.AddAttribute(15, nameof(HooshvareModelSelector.ModelConfigurationId), _modelConfigurationId);
                builder.AddAttribute(16, nameof(HooshvareModelSelector.ModelConfigurationIdChanged),
                    EventCallback.Factory.Create<Guid?>(this, OnVisitorModelChangedAsync));
                builder.AddAttribute(17, nameof(HooshvareModelSelector.Compact), true);
                builder.CloseComponent();
            }
        };
    }

    private Task OnVisitorContextUsageChangedAsync(HooshvareContextUsageDto? usage)
    {
        _hooshvareContextUsage = usage;
        RebuildComposerToolbar();
        return Task.CompletedTask;
    }

    private Task OnVisitorModelChangedAsync(Guid? modelConfigurationId)
    {
        _modelConfigurationId = modelConfigurationId;
        RebuildComposerToolbar();
        return Task.CompletedTask;
    }

    private async Task RefreshVisitorContextUsageAsync()
    {
        if (_inbox is not { AllowComposerContext: true } || _session is null)
        {
            return;
        }

        try
        {
            var sessionUsage = await HooshvareContextUsageAppService.GetSessionUsageAsync(_session.ChatSessionId);
            _hooshvareContextUsage = sessionUsage?.Usage;
            RebuildComposerToolbar();
        }
        catch (Exception exception)
        {
            Logger.LogDebug(
                exception,
                "LiveChat visitor UI could not load hooshvare context usage. ChatSessionId={ChatSessionId}",
                _session.ChatSessionId);
        }
    }

    private ChatSessionListDto BuildSessionListDto(ChatSessionDto? backendSession = null)
    {
        var session = backendSession ?? BuildSessionDto();

        return new ChatSessionListDto
        {
            Id = session.Id,
            TenantId = session.TenantId,
            Title = session.Title,
            AccessMode = session.AccessMode,
            ConversationKind = session.ConversationKind,
            ChannelOrigin = session.ChannelOrigin,
            Status = session.Status,
            AssistantWorkspaceId = session.AssistantWorkspaceId,
            AssistantWorkspaceName = session.AssistantWorkspaceName,
            AssistantId = session.AssistantId,
            IsExternallyOrchestrated = session.IsExternallyOrchestrated,
            LastMessageTime = _messengerState.Messages.LastOrDefault()?.CreationTime ?? session.LastMessageTime,
            ParticipantCount = session.Participants.Count,
            CreationTime = session.CreationTime
        };
    }

    private ChatSessionDto BuildSessionDto()
    {
        return new ChatSessionDto
        {
            Id = _session!.ChatSessionId,
            Title = _inbox?.Name ?? L["LiveChat"].Value,
            AccessMode = CurrentUser.Id.HasValue ? AccessMode.PublicAuthenticated : AccessMode.PublicAnonymous,
            ConversationKind = ConversationKind.Support,
            ChannelOrigin = ChannelOrigin.Widget,
            Status = ChatSessionStatus.Open,
            CreationTime = DateTime.Now,
            Participants =
            {
                new ChatParticipantDto
                {
                    SessionId = _session.ChatSessionId,
                    UserId = CurrentUser.Id,
                    AnonymousVisitorId = _anonymousVisitorId,
                    ParticipantKind = ChatMessageSenderKind.Visitor,
                    DisplayName = CurrentUser.Id.HasValue ? CurrentUser.UserName : L["LiveChat:Visitor"].Value,
                    JoinedAt = DateTime.Now
                }
            }
        };
    }

    private Task OnDraftChangedAsync(string draft)
    {
        _messengerState.DraftMessage = draft;
        return Task.CompletedTask;
    }

    private Task OnVisitorTypingAsync(string draft) => PublishVisitorTypingAsync(draft);

    private async Task PublishVisitorTypingAsync(string? draft)
    {
        if (_session is null)
        {
            return;
        }

        var typing = !string.IsNullOrWhiteSpace(draft);
        var now = DateTime.UtcNow;
        if (!LiveChatTypingThrottle.ShouldSend(
                typing,
                _visitorTypingSent,
                now,
                _lastVisitorTypingSentUtc,
                VisitorTypingThrottle))
        {
            return;
        }

        _visitorTypingSent = typing;
        _lastVisitorTypingSentUtc = now;
        try
        {
            await HubClientService.NotifyVisitorTypingAsync(
                _session.ChatSessionId,
                typing,
                _anonymousVisitorId);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(
                ex,
                "LiveChat visitor typing notice was not sent. ExceptionType={ExceptionType}",
                ex.GetType().Name);
        }
    }

    private Task OnVisitorShortcutSelectedAsync(string shortcut)
    {
        if (string.IsNullOrWhiteSpace(shortcut))
        {
            return Task.CompletedTask;
        }

        _messengerState.DraftMessage = $"{shortcut.Trim()}: ";
        _messengerState.NotifyStateChanged();
        return Task.CompletedTask;
    }

    private Task OnDraftAttachmentsChangedAsync(List<Guid> attachmentFileIds)
    {
        _messengerState.DraftAttachmentFileIds = attachmentFileIds;
        return Task.CompletedTask;
    }

    private Task OnDraftMetadataChangedAsync(ChatMessageMetadataModel? metadata)
    {
        _messengerState.DraftMetadata = metadata;
        return Task.CompletedTask;
    }

    private string ResolveAnonymousVisitorId()
    {
        if (!string.IsNullOrWhiteSpace(_anonymousVisitorId))
        {
            return _anonymousVisitorId;
        }

        return Guid.NewGuid().ToString("N");
    }

    private async Task<bool> TryRestoreStoredSessionAsync()
    {
        if (_inbox is null)
        {
            return false;
        }

        try
        {
            var storedJson = await LocalStorage.GetItemAsync(GetVisitorSessionStorageKey());
            if (string.IsNullOrWhiteSpace(storedJson))
            {
                _storedSessionRestoreCompleted = true;
                Logger.LogDebug(
                    "LiveChat visitor UI found no stored session. InboxId={InboxId}",
                    _inbox.InboxId);
                return false;
            }

            var stored = JsonSerializer.Deserialize<StoredVisitorSessionState>(storedJson);
            if (stored is null ||
                stored.InboxId != _inbox.InboxId ||
                stored.ChatSessionId == Guid.Empty ||
                stored.SessionProfileId == Guid.Empty)
            {
                Logger.LogDebug(
                    "LiveChat visitor UI ignored invalid stored session. InboxId={InboxId}, StoredInboxId={StoredInboxId}, ChatSessionId={ChatSessionId}",
                    _inbox.InboxId,
                    stored?.InboxId,
                    stored?.ChatSessionId);
                await ClearStoredSessionAsync();
                _storedSessionRestoreCompleted = true;
                return false;
            }

            _anonymousVisitorId = string.IsNullOrWhiteSpace(stored.AnonymousVisitorId)
                ? ResolveAnonymousVisitorId()
                : stored.AnonymousVisitorId;

            _contactId = stored.ContactId is { } storedContactId && storedContactId != Guid.Empty
                ? storedContactId
                : _contactId;

            var restored = new LiveChatVisitorSessionDto
            {
                SessionProfileId = stored.SessionProfileId,
                ChatSessionId = stored.ChatSessionId,
                HandoffMode = stored.HandoffMode,
                InitialMessage = _inbox.WelcomeMessage,
                Agent = stored.HandoffMode == (int)HandoffMode.Ai
                    ? CreateAiVisitorAgent(_inbox.Agent)
                    : _inbox.Agent
            };

            _session = restored;
            await PollAsync();
            if (_session is null)
            {
                _storedSessionRestoreCompleted = true;
                return false;
            }

            _statusText = _session.InitialMessage ?? _statusText;
            ApplyAgent(_session.Agent);
            ApplySessionState();
            await RefreshVisitorComposerCapabilitiesAsync();

            // Poll may clear the session when the operator already closed it.
            if (_session is null)
            {
                _storedSessionRestoreCompleted = true;
                return false;
            }

            await JoinHubSessionAsync();
            await PersistCurrentSessionAsync();
            BeginAiOpeningWaitIfNeeded();

            Logger.LogDebug(
                "LiveChat visitor UI restored stored session. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, InboxId={InboxId}, HandoffMode={HandoffMode}",
                _session.SessionProfileId,
                _session.ChatSessionId,
                _inbox.InboxId,
                _session.HandoffMode);
            _storedSessionRestoreCompleted = true;
            return true;
        }
        catch (InvalidOperationException)
        {
            // Safety net if restore is ever invoked before the circuit is interactive.
            Logger.LogDebug(
                "LiveChat visitor UI localStorage restore deferred until the browser circuit is interactive. InboxId={InboxId}",
                _inbox.InboxId);
            return false;
        }
        catch (JSException exception)
        {
            Logger.LogDebug(
                exception,
                "LiveChat visitor UI localStorage restore failed in browser. InboxId={InboxId}",
                _inbox.InboxId);
            _storedSessionRestoreCompleted = true;
            return false;
        }
        catch (Exception exception)
        {
            Logger.LogDebug(
                exception,
                "LiveChat visitor UI failed to restore stored session. InboxId={InboxId}",
                _inbox.InboxId);
            await ClearStoredSessionAsync();
            _session = null;
            ApplyResolvedInboxState();
            _storedSessionRestoreCompleted = true;
            return false;
        }
    }

    private async Task PersistCurrentSessionAsync()
    {
        if (_inbox is null || _session is null)
        {
            return;
        }

        try
        {
            _anonymousVisitorId = ResolveAnonymousVisitorId();
            var stored = new StoredVisitorSessionState
            {
                InboxId = _inbox.InboxId,
                SessionProfileId = _session.SessionProfileId,
                ChatSessionId = _session.ChatSessionId,
                HandoffMode = _session.HandoffMode,
                AnonymousVisitorId = _anonymousVisitorId,
                ContactId = _contactId,
                StoredAtUtc = DateTime.UtcNow
            };

            await LocalStorage.SetItemAsync(
                GetVisitorSessionStorageKey(),
                JsonSerializer.Serialize(stored));

            _currentSessionPersisted = true;
            Logger.LogDebug(
                "LiveChat visitor UI persisted session. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, InboxId={InboxId}, HandoffMode={HandoffMode}",
                stored.SessionProfileId,
                stored.ChatSessionId,
                stored.InboxId,
                stored.HandoffMode);
        }
        catch (InvalidOperationException exception)
        {
            Logger.LogDebug(
                exception,
                "LiveChat visitor UI session persistence deferred because localStorage is not interactive yet. ChatSessionId={ChatSessionId}",
                _session.ChatSessionId);
        }
        catch (JSException exception)
        {
            Logger.LogDebug(
                exception,
                "LiveChat visitor UI session persistence failed in browser. ChatSessionId={ChatSessionId}",
                _session.ChatSessionId);
        }
    }

    private async Task ClearStoredSessionAsync()
    {
        try
        {
            await LocalStorage.RemoveItemAsync(GetVisitorSessionStorageKey());
            Logger.LogDebug(
                "LiveChat visitor UI cleared stored session. StorageKey={StorageKey}",
                GetVisitorSessionStorageKey());
        }
        catch (InvalidOperationException exception)
        {
            Logger.LogDebug(
                exception,
                "LiveChat visitor UI localStorage clear deferred until the browser circuit is interactive. StorageKey={StorageKey}",
                GetVisitorSessionStorageKey());
        }
        catch (JSException exception)
        {
            Logger.LogDebug(
                exception,
                "LiveChat visitor UI localStorage clear failed in browser. StorageKey={StorageKey}",
                GetVisitorSessionStorageKey());
        }
    }

    private string GetVisitorSessionStorageKey()
    {
        var scope = string.IsNullOrWhiteSpace(_invitationToken)
            ? _embedToken
            : $"{_embedToken}:{_invitationToken}";

        return $"{VisitorSessionStorageKeyPrefix}:{scope}";
    }

    private void StartAiResponseWaitIfNeeded()
    {
        if (_session is null)
        {
            return;
        }

        var mode = (HandoffMode)_session.HandoffMode;
        if (!VisitorAiWait.ShouldEnter(mode, InboxStartsWithAi, HasAssistantReplyAfterLastVisitorMessage()))
        {
            if (mode == HandoffMode.Operator && _messengerState.IsWaitingForAiResponse)
            {
                _messengerState.CompleteAiResponseWait();
                CancelAiResponseFollowUpPolling();
            }

            Logger.LogDebug(
                "LiveChat visitor UI did not enter AI wait state. HasSession={HasSession}, HandoffMode={HandoffMode}",
                _session is not null,
                _session?.HandoffMode);
            return;
        }

        if (_messengerState.IsWaitingForAiResponse)
        {
            return;
        }

        _messengerState.IsWaitingForAiResponse = true;
        _messengerState.NotifyStateChanged();

        Logger.LogDebug(
            "LiveChat visitor UI entered AI wait state. ChatSessionId={ChatSessionId}",
            _session.ChatSessionId);
    }

    private void CompleteAiResponseWaitIfReplyArrived(string source)
    {
        if (!_messengerState.IsWaitingForAiResponse || !HasAssistantReplyAfterLastVisitorMessage())
        {
            return;
        }

        _messengerState.CompleteAiResponseWait();
        CancelAiResponseFollowUpPolling();

        Logger.LogDebug(
            "LiveChat visitor UI completed AI wait from {Source}. ChatSessionId={ChatSessionId}, MessageCount={MessageCount}",
            source,
            _session?.ChatSessionId,
            _messengerState.Messages.Count);
    }

    private bool HasAssistantReplyAfterLastVisitorMessage()
    {
        var lastVisitorMessage = _messengerState.Messages
            .Where(message => message.SenderKind == ChatMessageSenderKind.Visitor)
            .OrderByDescending(message => message.CreationTime)
            .FirstOrDefault();

        if (lastVisitorMessage is null)
        {
            return _messengerState.Messages.Any(message => message.SenderKind == ChatMessageSenderKind.Assistant);
        }

        return _messengerState.Messages.Any(message =>
            message.CreationTime >= lastVisitorMessage.CreationTime &&
            message.SenderKind == ChatMessageSenderKind.Assistant);
    }

    private void StartAiResponseFollowUpPolling()
    {
        if (!_messengerState.IsWaitingForAiResponse)
        {
            return;
        }

        CancelAiResponseFollowUpPolling();
        _aiResponsePollCts = new CancellationTokenSource();
        _ = PollForAiResponseAsync(_aiResponsePollCts.Token);
    }

    private async Task PollForAiResponseAsync(CancellationToken cancellationToken)
    {
        // 9.4 (sufi-chain#340): no 18s stop. Keep the typing state and keep polling until the
        // reply arrives, the session closes, or the page is disposed.
        while (!cancellationToken.IsCancellationRequested &&
               _messengerState.IsWaitingForAiResponse)
        {
            try
            {
                await Task.Delay(AiResponsePollDelay, cancellationToken);
                if (cancellationToken.IsCancellationRequested || !_messengerState.IsWaitingForAiResponse)
                {
                    return;
                }

                Logger.LogDebug(
                    "LiveChat visitor UI follow-up poll for AI response. ChatSessionId={ChatSessionId}",
                    _session?.ChatSessionId);

                await InvokeAsync(PollAsync);
            }
            catch (TaskCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                Logger.LogDebug(
                    exception,
                    "LiveChat visitor UI follow-up AI response poll failed. ChatSessionId={ChatSessionId}",
                    _session?.ChatSessionId);
                return;
            }
        }

    }

    private void CancelAiResponseFollowUpPolling()
    {
        var pollCts = Interlocked.Exchange(ref _aiResponsePollCts, null);
        DisposeCancellationSource(pollCts);
    }

    private void StartPresencePolling()
    {
        CancelPresencePolling();
        _presencePollCts = new CancellationTokenSource();
        _ = PollPresenceAsync(_presencePollCts.Token);
    }

    private async Task PollPresenceAsync(CancellationToken cancellationToken)
    {
        var delay = TimeSpan.Zero;
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (delay > TimeSpan.Zero)
                {
                    await Task.Delay(delay, cancellationToken);
                }

                delay = PresenceRefreshInterval;
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                if (_session is not null)
                {
                    await InvokeAsync(async () =>
                    {
                        await PollAsync();
                        await InvokeAsync(StateHasChanged);
                    });
                    continue;
                }

                if (_inbox is null)
                {
                    continue;
                }

                await InvokeAsync(async () =>
                {
                    var inbox = await VisitorAppService.ResolveInboxAsync(_embedToken);
                    _inbox = inbox;
                    ApplyInboxAgent(inbox.Agent);
                    await InvokeAsync(StateHasChanged);
                });
            }
            catch (TaskCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                Logger.LogDebug(
                    exception,
                    "LiveChat visitor UI presence refresh failed. HasSession={HasSession}",
                    _session is not null);
            }
        }
    }

    private Task OnOperatorTypingAsync(ChatTypingDto notice)
    {
        if (_session is null || notice.SessionId != _session.ChatSessionId)
        {
            return Task.CompletedTask;
        }

        var version = Interlocked.Increment(ref _operatorTypingVersion);
        return InvokeAsync(async () =>
        {
            _operatorTyping = notice.IsTyping;
            StateHasChanged();
            if (!notice.IsTyping)
            {
                return;
            }

            try
            {
                await Task.Delay(OperatorTypingLifetime);
            }
            catch (TaskCanceledException)
            {
                return;
            }

            if (version == _operatorTypingVersion)
            {
                _operatorTyping = false;
                await InvokeAsync(StateHasChanged);
            }
        });
    }

    private void CancelPresencePolling()
    {
        var pollCts = Interlocked.Exchange(ref _presencePollCts, null);
        DisposeCancellationSource(pollCts);
    }

    private sealed class StoredVisitorSessionState
    {
        public Guid InboxId { get; set; }
        public Guid SessionProfileId { get; set; }
        public Guid ChatSessionId { get; set; }
        public int HandoffMode { get; set; }
        public string? AnonymousVisitorId { get; set; }
        public Guid? ContactId { get; set; }
        public DateTime StoredAtUtc { get; set; }
    }

    public async ValueTask DisposeAsync()
    {
        HubClientService.MessageReceived -= OnHubMessageReceivedAsync;
        HubClientService.SessionUpdated -= OnHubSessionUpdatedAsync;
        HubClientService.TypingChanged -= OnOperatorTypingAsync;
        CancelAiResponseFollowUpPolling();
        CancelHubFallbackPolling();
        CancelPresencePolling();

        _expandRef?.Dispose();
        _expandRef = null;

        if (_embedModule is not null)
        {
            try
            {
                await _embedModule.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
            }

            _embedModule = null;
        }

        if (_hubSubscription is not null)
        {
            await _hubSubscription.DisposeAsync();
            _hubSubscription = null;
        }
    }
}
