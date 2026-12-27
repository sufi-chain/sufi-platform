using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using Volo.Abp;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Ticketing;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Identity.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using SufiChain.SufiPlatform.SufiForms;
using Volo.Abp.Domain.Entities;
using SufiChain.SufiPlatform.SufiForms.Integration;
using System.Text.Json;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;

/// <summary>
/// Public visitor surface. The browser widget/page calls ONLY this service; it proxies
/// message sends through Chat so no Chat credentials/APIs reach the client. Never surfaces
/// workspace names, embed tokens (beyond the one presented), API keys, or operator ids.
/// </summary>
public class LiveChatVisitorAppService : SufiApplicationService, ILiveChatVisitorAppService
{
    private readonly ILiveChatInboxResolver _inboxResolver;
    private readonly ILiveChatSessionStarter _sessionStarter;
    private readonly ILiveChatSessionProfileRepository _sessionRepository;
    private readonly ILiveChatChatIntegration _chatIntegration;
    private readonly LiveChatPresenceService _presenceService;
    private readonly IOperatorPresenceRepository _presenceRepository;
    private readonly IIdentityUserIntegrationService _userIntegrationService;
    private readonly IStringLocalizer<LiveChatResource> _localizer;
    private readonly ILogger<LiveChatVisitorAppService> _logger;
    private readonly LiveChatVisitorAccessChecker _access;
    private readonly IChatParticipantRepository _chatParticipantRepository;

    public LiveChatVisitorAppService(
        ILiveChatInboxResolver inboxResolver,
        ILiveChatSessionStarter sessionStarter,
        ILiveChatSessionProfileRepository sessionRepository,
        ILiveChatChatIntegration chatIntegration,
        LiveChatPresenceService presenceService,
        IOperatorPresenceRepository presenceRepository,
        IIdentityUserIntegrationService userIntegrationService,
        IStringLocalizer<LiveChatResource> localizer,
        ILogger<LiveChatVisitorAppService> logger,
        LiveChatVisitorAccessChecker access,
        IChatParticipantRepository chatParticipantRepository)
    {
        _inboxResolver = inboxResolver;
        _sessionStarter = sessionStarter;
        _sessionRepository = sessionRepository;
        _chatIntegration = chatIntegration;
        _presenceService = presenceService;
        _presenceRepository = presenceRepository;
        _userIntegrationService = userIntegrationService;
        _localizer = localizer;
        _logger = logger;
        _access = access;
        _chatParticipantRepository = chatParticipantRepository;
    }

    /// <summary>
    /// A presented embed token wins. An empty token uses the seeded default inbox and
    /// keeps that inbox's embed token on the server.
    /// </summary>
    protected virtual async Task<(LiveChatInboxPolicy Inbox, string EmbedToken)> RequireVisitorInboxAsync(string? embedToken)
    {
        if (!string.IsNullOrWhiteSpace(embedToken))
        {
            var presented = embedToken.Trim();
            var presentedInbox = await _inboxResolver.FindByEmbedTokenAsync(presented);
            if (presentedInbox == null)
            {
                LogEmbedRejection(presented, LiveChatEmbedRejectionLog.Unknown, inbox: null);
                throw new BusinessException(LiveChatErrorCodes.InboxNotFound);
            }

            await EnsureEmbedBindingAsync(presentedInbox, presented);
            return (presentedInbox, presented);
        }

        if (!await FeatureChecker.IsEnabledAsync(HelpDeskFeatures.Names.LiveChat))
        {
            throw new BusinessException(LiveChatErrorCodes.InboxNotFound);
        }

        var inboxId = await ResolveTokenlessInboxIdAsync();

        var policy = await _inboxResolver.FindByIdAsync(inboxId)
                     ?? throw new BusinessException(LiveChatErrorCodes.InboxNotFound);
        if (!policy.AllowAnonymous)
        {
            throw new BusinessException(LiveChatErrorCodes.InboxNotFound);
        }

        LiveChatInboxConfig stored;
        try
        {
            stored = await LazyServiceProvider.LazyGetRequiredService<ILiveChatInboxConfigRepository>().GetAsync(inboxId);
        }
        catch (EntityNotFoundException)
        {
            throw new BusinessException(LiveChatErrorCodes.InboxNotFound);
        }

        if (!stored.IsActive || string.IsNullOrWhiteSpace(stored.EmbedToken))
        {
            throw new BusinessException(LiveChatErrorCodes.InboxNotFound);
        }

        return (policy, stored.EmbedToken);
    }

    /// <summary>
    /// Public launcher and tokenless /support/chat. The only input is
    /// <see cref="HelpDeskSettings.LiveChatDefaultInboxId"/>. Other anonymous inboxes are not candidates.
    /// </summary>
    protected virtual async Task<Guid> ResolveTokenlessInboxIdAsync()
    {
        var inboxId = LiveChatDefaultInboxSetting.Parse(
            await SettingProvider.GetOrNullAsync(HelpDeskSettings.LiveChatDefaultInboxId));
        return inboxId ?? throw new BusinessException(LiveChatErrorCodes.InboxNotFound);
    }

    public virtual async Task<LiveChatVisitorInboxDto> ResolveInboxAsync(string embedToken)
    {
        var (inbox, _) = await RequireVisitorInboxAsync(embedToken);

        _logger.LogDebug(
            "Resolved LiveChat visitor inbox. InboxId={InboxId}, ProjectId={ProjectId}, AiEnabled={AiEnabled}, InitialHandoffMode={InitialHandoffMode}, DefaultAiHooshvareId={DefaultAiHooshvareId}, EffectiveWorkspaceId={WorkspaceId}, EffectiveWorkspaceName={WorkspaceName}",
            inbox.InboxId,
            inbox.ProjectId,
            inbox.AiEnabled,
            inbox.InitialHandoffMode,
            inbox.DefaultAiHooshvareId,
            inbox.AiWorkspaceId,
            inbox.AiWorkspaceDisplayName);

        var dto = new LiveChatVisitorInboxDto
        {
            InboxId = inbox.InboxId,
            Name = inbox.ProjectId.ToString(), // Inbox display name resolved host-side; widget shows a generic label.
            AllowAnonymous = inbox.AllowAnonymous,
            RequireContactBeforeChat = inbox.RequireContactBeforeChat,
            ContactFormTitle = inbox.ContactFormTitle,
            ContactFormHint = inbox.ContactFormHint,
            AiEnabled = inbox.AiEnabled,
            InitialHandoffMode = (int)inbox.InitialHandoffMode,
            WelcomeMessage = LiveChatWidgetOptions.NormalizeStarterText(inbox.StarterText),
            AllowComposerEmoji = inbox.AllowComposerEmoji,
            AllowComposerAudio = inbox.AllowComposerAudio,
            AllowComposerAttachment = inbox.AllowComposerAttachment,
            AllowComposerModelSelector = inbox.AllowComposerModelSelector,
            AllowComposerContext = inbox.AllowComposerContext,
            PostCloseRatingEnabled = inbox.PostCloseRatingEnabled,
            PrimaryColor = inbox.PrimaryColor,
            TextColor = inbox.TextColor,
            HooshvareId = inbox.DefaultAiHooshvareId,
            WorkspaceId = inbox.AiWorkspaceId,
            ProjectId = inbox.ProjectId,
            ShortcutPrompts = ResolveVisitorShortcutPrompts(inbox.ShortcutPromptsJson),
            Agent = await BuildAgentForInboxAsync(inbox)
        };

        if (LiveChatInteractiveIntakeGate.HasConfiguration(inbox) &&
            await FeatureChecker.IsEnabledAsync(HelpDeskFeatures.Names.LiveChatInteractiveIntake))
        {
            dto.LanguageStepEnabled = LiveChatInteractiveIntakeGate.LanguageStepActive(true, inbox);
            dto.OfferedLanguages = dto.LanguageStepEnabled
                ? LiveChatInteractiveIntakeGate.OrderLanguages(inbox.OfferedLanguages)
                : new List<string>();
            dto.IntakeFormDefinitionId = LiveChatInteractiveIntakeGate.IntakeActive(true, inbox)
                ? inbox.IntakeFormDefinitionId
                : null;
        }

        return dto;
    }

    public virtual async Task<LiveChatIntakeProgressDto> GetIntakeProgressAsync(LiveChatIntakeProgressInput input)
    {
        var (inbox, _) = await RequireVisitorInboxAsync(input.EmbedToken);

        if (!LiveChatInteractiveIntakeGate.HasConfiguration(inbox) ||
            !await FeatureChecker.IsEnabledAsync(HelpDeskFeatures.Names.LiveChatInteractiveIntake) ||
            !LiveChatInteractiveIntakeGate.IntakeActive(true, inbox))
        {
            return new LiveChatIntakeProgressDto { IsComplete = true };
        }

        var forms = LazyServiceProvider.LazyGetRequiredService<IFormChatIntakeIntegrationService>();
        FormChatIntakeProgressDto progress;
        try
        {
            progress = await forms.GetProgressAsync(inbox.IntakeFormDefinitionId!.Value, MapIntakeAnswers(input.Answers));
        }
        catch (BusinessException ex) when (IsIntakeFailure(ex))
        {
            throw IntakeIncomplete(ex);
        }

        return new LiveChatIntakeProgressDto
        {
            IsComplete = progress.IsComplete,
            Question = progress.Question == null
                ? null
                : new LiveChatIntakeQuestionDto
                {
                    FieldKey = progress.Question.FieldKey,
                    Prompt = progress.Question.Prompt,
                    IsRequired = progress.Question.IsRequired,
                    AllowCustomAnswer = progress.Question.AllowCustomAnswer,
                    Options = progress.Question.Options
                        .Select(option => new LiveChatIntakeOptionDto
                        {
                            Key = option.Key,
                            Label = option.Label
                        })
                        .ToList()
                }
        };
    }

    private async Task<LiveChatSessionIntakeLink?> PrepareIntakeAsync(
        LiveChatInboxPolicy inbox,
        StartVisitorSessionInput input,
        string? anonymousVisitorId)
    {
        if (!LiveChatInteractiveIntakeGate.HasConfiguration(inbox) ||
            !await FeatureChecker.IsEnabledAsync(HelpDeskFeatures.Names.LiveChatInteractiveIntake))
        {
            return null;
        }

        string? language = null;
        if (LiveChatInteractiveIntakeGate.LanguageStepActive(true, inbox))
        {
            language = LiveChatInteractiveIntakeGate.MatchOfferedLanguage(inbox.OfferedLanguages, input.Culture);
            if (language == null)
            {
                throw new BusinessException(LiveChatErrorCodes.LanguageRequired);
            }
        }

        if (!LiveChatInteractiveIntakeGate.IntakeActive(true, inbox))
        {
            return language == null
                ? null
                : new LiveChatSessionIntakeLink { Language = language };
        }

        if (input.TicketIntakeDraftId is Guid ticketDraftId && ticketDraftId != Guid.Empty)
        {
            var intakeBinder = LazyServiceProvider.LazyGetService<ILiveChatTicketIntakeBinder>();
            var existingRecordId = intakeBinder == null
                ? null
                : await intakeBinder.FindSubmittedFormRecordAsync(
                    ticketDraftId,
                    inbox.IntakeFormDefinitionId!.Value,
                    CurrentUser.Id,
                    anonymousVisitorId);
            if (existingRecordId.HasValue)
            {
                return new LiveChatSessionIntakeLink
                {
                    FormRecordId = existingRecordId.Value,
                    Language = language
                };
            }
        }

        var forms = LazyServiceProvider.LazyGetRequiredService<IFormChatIntakeIntegrationService>();
        FormChatIntakeSubmissionDto submission;
        try
        {
            submission = await forms.SubmitAsync(
                inbox.IntakeFormDefinitionId!.Value,
                MapIntakeAnswers(input.IntakeAnswers));
        }
        catch (BusinessException ex) when (IsIntakeFailure(ex))
        {
            throw IntakeIncomplete(ex);
        }

        var answers = submission.Answers
            .Where(item => !string.IsNullOrWhiteSpace(item.FieldKey))
            .ToDictionary(item => item.FieldKey, item => item.Text, StringComparer.OrdinalIgnoreCase);

        return new LiveChatSessionIntakeLink
        {
            FormRecordId = submission.FormRecordId,
            Language = language,
            AnswersJson = JsonSerializer.Serialize(answers)
        };
    }

    private static bool IsIntakeFailure(BusinessException exception)
    {
        return exception.Code is
            SufiFormsErrorCodes.FormRecordRequiredFieldMissing or
            SufiFormsErrorCodes.FormChatIntakeAnswerRejected or
            SufiFormsErrorCodes.FormRecordFieldTypeMismatch or
            SufiFormsErrorCodes.FormDefinitionNotFound or
            SufiFormsErrorCodes.FormDefinitionNotPublished or
            SufiFormsErrorCodes.FormDefinitionArchived or
            SufiFormsErrorCodes.FormBranchRuleInvalid;
    }

    private static BusinessException IntakeIncomplete(BusinessException source)
    {
        var exception = new BusinessException(LiveChatErrorCodes.IntakeIncomplete);
        exception.WithData("field", source.Data.Contains("field") ? source.Data["field"]! : string.Empty);
        exception.WithData("reason", source.Data.Contains("reason") ? source.Data["reason"]! : source.Code ?? string.Empty);
        return exception;
    }

    private static List<FormChatIntakeAnswerDto> MapIntakeAnswers(List<LiveChatIntakeAnswerInput>? answers)
    {
        return (answers ?? new List<LiveChatIntakeAnswerInput>())
            .Select(item => new FormChatIntakeAnswerDto
            {
                FieldKey = item.FieldKey,
                Text = item.Text,
                SelectedOptionKey = item.SelectedOptionKey,
                IsCustomAnswer = item.IsCustomAnswer
            })
            .ToList();
    }

    private List<string> ResolveVisitorShortcutPrompts(string? shortcutPromptsJson)
    {
        return HooshvareShortcutPromptsDocument
            .Resolve(shortcutPromptsJson, CultureInfo.CurrentUICulture.Name, StringLocalizerFactory)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Select(item => item.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    public virtual async Task<LiveChatVisitorContactDto> SubmitVisitorContactAsync(SubmitVisitorContactInput input)
    {
        var (inbox, _) = await RequireVisitorInboxAsync(input.EmbedToken);
        using var tenantScope = BeginInboxTenant(inbox);

        if (!inbox.AllowAnonymous && CurrentUser.Id is null)
        {
            throw new BusinessException(LiveChatErrorCodes.AnonymousNotAllowed);
        }

        var bridge = LazyServiceProvider.LazyGetService<ILiveChatCrmInvitationBridgeAppService>()
                     ?? throw new BusinessException(LiveChatErrorCodes.CrmBridgeUnavailable);

        var contact = await bridge.CreateVisitorContactAsync(new CreateLiveChatVisitorContactInput
        {
            FirstName = input.FirstName,
            Surname = input.Surname,
            PhoneNumber = input.PhoneNumber
        });

        return new LiveChatVisitorContactDto
        {
            ContactId = contact.ContactId,
            DisplayName = contact.DisplayName,
            FirstName = contact.FirstName,
            Surname = contact.Surname,
            PhoneNumber = contact.PhoneNumber
        };
    }

    public virtual async Task<LiveChatVisitorSessionDto> StartSessionAsync(StartVisitorSessionInput input)
    {
        var isAnonymous = CurrentUser.Id is null;
        var displayName = input.VisitorDisplayName;
        LiveChatCrmInvitationContextDto? visitorContactContext = null;

        var (inbox, embedToken) = await RequireVisitorInboxAsync(input.EmbedToken);
        using var tenantScope = BeginInboxTenant(inbox);

        var bridge = LazyServiceProvider.LazyGetService<ILiveChatCrmInvitationBridgeAppService>();

        if (!string.IsNullOrWhiteSpace(input.InvitationToken))
        {
            if (bridge == null)
            {
                throw new BusinessException(LiveChatErrorCodes.CrmBridgeUnavailable);
            }

            visitorContactContext = await bridge.ValidateInvitationAsync(input.InvitationToken);
            displayName = visitorContactContext.DisplayName;
        }
        else if (HasVisitorContactFields(input) && (input.ContactId is null || input.ContactId == Guid.Empty))
        {
            if (bridge == null)
            {
                throw new BusinessException(LiveChatErrorCodes.CrmBridgeUnavailable);
            }

            // Same application-service unit of work as the session insert. A failed start rolls the new contact back.
            // A later start with the same phone reuses the contact inside CreateVisitorContactAsync.
            visitorContactContext = await bridge.CreateVisitorContactAsync(new CreateLiveChatVisitorContactInput
            {
                FirstName = input.FirstName!,
                Surname = input.Surname!,
                PhoneNumber = input.PhoneNumber!
            });
            input.ContactId = visitorContactContext.ContactId;
            displayName = visitorContactContext.DisplayName;
        }
        else if (isAnonymous && inbox.RequireContactBeforeChat)
        {
            if (!input.ContactId.HasValue || input.ContactId == Guid.Empty)
            {
                throw new BusinessException(LiveChatErrorCodes.ContactRequired);
            }

            if (bridge == null)
            {
                throw new BusinessException(LiveChatErrorCodes.CrmBridgeUnavailable);
            }

            visitorContactContext = await bridge.GetContactAsync(input.ContactId.Value);
            displayName = visitorContactContext.DisplayName;
        }
        else if (input.ContactId.HasValue && input.ContactId != Guid.Empty && bridge != null)
        {
            visitorContactContext = await bridge.GetContactAsync(input.ContactId.Value);
            displayName = visitorContactContext.DisplayName;
        }

        displayName = string.IsNullOrWhiteSpace(displayName)
            ? (isAnonymous ? Localize("LiveChat:Visitor") : CurrentUser.UserName)
            : displayName;

        var anonymousVisitorId = string.IsNullOrWhiteSpace(input.AnonymousVisitorId)
            ? GuidGenerator.Create().ToString("N")
            : input.AnonymousVisitorId;

        var intakeBinder = LazyServiceProvider.LazyGetService<ILiveChatTicketIntakeBinder>();
        if (intakeBinder != null && await intakeBinder.IsRequiredAsync(inbox.ProjectId))
        {
            if (input.TicketIntakeDraftId is not Guid ticketIntakeDraftId || ticketIntakeDraftId == Guid.Empty)
            {
                throw new BusinessException(LiveChatErrorCodes.TicketIntakeRequired);
            }

            await intakeBinder.EnsureReadyAsync(
                inbox.ProjectId,
                ticketIntakeDraftId,
                CurrentUser.Id,
                anonymousVisitorId);
        }

        var intakeLink = await PrepareIntakeAsync(inbox, input, anonymousVisitorId);
        var profile = await _sessionStarter.StartForVisitorAsync(
            embedToken,
            displayName,
            isAnonymous,
            anonymousVisitorId,
            input.InvitationToken,
            visitorContactContext,
            visitorCulture: intakeLink?.Language ?? input.Culture,
            intake: intakeLink);

        if (intakeBinder != null &&
            input.TicketIntakeDraftId is Guid boundDraftId &&
            boundDraftId != Guid.Empty)
        {
            await intakeBinder.BindToChatSessionAsync(
                boundDraftId,
                profile.ChatSessionId,
                CurrentUser.Id,
                anonymousVisitorId);
            profile.SetTicketIntakeDraft(boundDraftId);
            await _sessionRepository.UpdateAsync(profile, autoSave: true);
        }

        _logger.LogDebug(
            "Started LiveChat visitor session. SessionProfileId={SessionProfileId}, ChatSessionId={ChatSessionId}, InboxId={InboxId}, ProjectId={ProjectId}, HandoffMode={HandoffMode}, AiEnabled={AiEnabled}, EffectiveWorkspaceId={WorkspaceId}, EffectiveWorkspaceName={WorkspaceName}",
            profile.Id,
            profile.ChatSessionId,
            profile.InboxId,
            profile.ProjectId,
            profile.HandoffMode,
            inbox.AiEnabled,
            inbox.AiWorkspaceId,
            inbox.AiWorkspaceDisplayName);

        return new LiveChatVisitorSessionDto
        {
            SessionProfileId = profile.Id,
            ChatSessionId = profile.ChatSessionId,
            HandoffMode = (int)profile.HandoffMode,
            AnonymousVisitorId = anonymousVisitorId,
            ContactId = visitorContactContext?.ContactId,
            InitialMessage = null,
            Agent = await BuildAgentForProfileAsync(profile)
        };
    }

    public virtual async Task<LiveChatVisitorMessageDto> SendVisitorMessageAsync(SendVisitorMessageInput input)
    {
        var hasBody = !string.IsNullOrWhiteSpace(input.Body);
        var hasAttachments = input.AttachmentFileIds.Count > 0;
        var hasMetadata = input.Metadata != null;
        if (!hasBody && !hasAttachments && !hasMetadata)
        {
            return new LiveChatVisitorMessageDto
            {
                SessionId = input.ChatSessionId,
                Body = input.Body ?? string.Empty,
                SenderKind = ChatMessageSenderKind.Visitor,
                AnonymousVisitorId = input.AnonymousVisitorId,
                AttachmentFileIds = input.AttachmentFileIds?.ToList() ?? []
            };
        }

        var profile = await _sessionRepository.FindByChatSessionIdAsync(input.ChatSessionId, includeDetails: false);
        if (profile == null || !await _access.IsOwningVisitorAsync(profile, input.AnonymousVisitorId))
        {
            // Same error as a missing session so a guessed id does not reveal that a chat exists.
            throw new BusinessException(LiveChatErrorCodes.SessionNotFound);
        }

        if (profile.IsAnonymous && CurrentUser.Id is null)
        {
            var inbox = await _inboxResolver.FindByIdAsync(profile.InboxId);
            if (inbox is { RequireContactBeforeChat: true })
            {
                var transcript = await _chatIntegration.ExportTranscriptAsync(input.ChatSessionId, includeInternal: false);
                if (!HasContactContext(transcript.Session))
                {
                    throw new BusinessException(LiveChatErrorCodes.ContactRequired);
                }
            }
        }

        // Proxy through Chat (Chat owns the message row). Visitor never calls Chat directly.
        _logger.LogDebug(
            "Sending LiveChat visitor message through Chat. ChatSessionId={ChatSessionId}, BodyLength={BodyLength}, AnonymousVisitorIdPresent={AnonymousVisitorIdPresent}, AttachmentCount={AttachmentCount}, HasMetadata={HasMetadata}",
            input.ChatSessionId,
            input.Body?.Length ?? 0,
            !string.IsNullOrWhiteSpace(input.AnonymousVisitorId),
            input.AttachmentFileIds.Count,
            input.Metadata != null);

        var anonymousVisitorId = await ResolveVisitorSendTokenAsync(input.ChatSessionId, input.AnonymousVisitorId);

        var sent = await _chatIntegration.PostVisitorMessageAsync(
            input.ChatSessionId,
            input.Body ?? string.Empty,
            anonymousVisitorId,
            input.AttachmentFileIds,
            input.Metadata,
            sessionProfileId: profile.Id);

        // Keep the idle-sweep worker from closing a session the visitor is still actively
        // using. Stamped after Chat accepts the message so a failed send does not extend life.
        profile.RecordActivity(Clock.Now);
        await _sessionRepository.UpdateAsync(profile);

       _logger.LogDebug(
            "LiveChat visitor message accepted by Chat. ChatSessionId={ChatSessionId}, MessageId={MessageId}",
            input.ChatSessionId,
            sent.Id);

        return MapVisitorMessage(sent);
    }

    public virtual async Task RequestHumanAsync(RequestHumanInput input)
    {
        var (inbox, _) = await RequireVisitorInboxAsync(input.EmbedToken);
        using var _ = BeginInboxTenant(inbox);

        var profile = await _sessionRepository.FindByChatSessionIdAsync(input.ChatSessionId, includeDetails: false);
        if (profile == null
            || profile.InboxId != inbox.InboxId
            || !await _access.IsOwningVisitorAsync(profile, input.AnonymousVisitorId))
        {
            throw new BusinessException(LiveChatErrorCodes.SessionNotFound);
        }

        if (profile.HandoffMode != HandoffMode.Ai)
        {
            return;
        }

        var online = await _presenceService.GetOnlineOperatorsAsync();
        var message = online.Count > 0
            ? Localize("LiveChat:ConnectingToAgent")
            : Localize("LiveChat:OfflineNote");

        if (online.Count == 0)
        {
            var transcript = await _chatIntegration.ExportTranscriptAsync(profile.ChatSessionId, includeInternal: false);
            if (transcript.Messages.Any(item =>
                    item.SenderKind == ChatMessageSenderKind.System
                    && string.Equals(item.Body, message, StringComparison.Ordinal)))
            {
                message = string.Empty;
            }
        }

        if (!string.IsNullOrWhiteSpace(message))
        {
            await _chatIntegration.SendSystemMessageAsync(profile.ChatSessionId, message);
        }

        await LazyServiceProvider.LazyGetRequiredService<ILiveChatHandoffService>()
            .ReturnToWaitingAsync(profile.Id, LiveChatHandoffReason.VisitorRequested);
    }

    /// <summary>
    /// A signed-in visitor is stored on a user row. The same browser also has an anonymous
    /// token row so the chat still sends after sign-out. While signed in, prefer the user row
    /// and do not stamp the token on the message. After sign-out, the token is the proof.
    /// </summary>
    protected virtual async Task<string?> ResolveVisitorSendTokenAsync(Guid chatSessionId, string? anonymousVisitorId)
    {
        if (CurrentUser.Id is { } userId &&
            await _chatParticipantRepository.IsParticipantAsync(chatSessionId, userId: userId))
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(anonymousVisitorId) &&
            await _chatParticipantRepository.IsParticipantAsync(chatSessionId, anonymousVisitorId: anonymousVisitorId))
        {
            return anonymousVisitorId;
        }

        throw new BusinessException(ChatErrorCodes.InvalidParticipant);
    }

    protected virtual bool HasContactContext(ChatSessionDto? session)
    {
        if (session?.ExtraProperties == null || session.ExtraProperties.Count == 0)
        {
            return false;
        }

        if (session.ExtraProperties.TryGetValue(LiveChatHooshvareInvitationContextHelper.ContactIdKey, out var contactIdObj) &&
            contactIdObj != null &&
            Guid.TryParse(contactIdObj.ToString(), out var contactId) &&
            contactId != Guid.Empty)
        {
            return true;
        }

        return session.ExtraProperties.TryGetValue(LiveChatHooshvareInvitationContextHelper.InvitationTokenKey, out var tokenObj) &&
               tokenObj != null &&
               !string.IsNullOrWhiteSpace(tokenObj.ToString());
    }

    public virtual async Task<LiveChatVisitorTranscriptDto> GetVisitorTranscriptAsync(
        Guid chatSessionId,
        string? visitorToken = null)
    {
        var profile = await _sessionRepository.FindByChatSessionIdAsync(chatSessionId, includeDetails: false);
        if (profile == null || !await _access.CanReadTranscriptAsync(profile, visitorToken))
        {
            // Missing and forbidden look the same. Do not export the transcript first.
            throw new BusinessException(LiveChatErrorCodes.SessionNotFound);
        }

        var transcript = await _chatIntegration.ExportTranscriptAsync(
            chatSessionId,
            includeInternal: false);

        return new LiveChatVisitorTranscriptDto
        {
            ChatSessionId = chatSessionId,
            HandoffMode = (int)profile.HandoffMode,
            IsClosed = profile.IsClosed,
            // HDT-17: drop an internal note even if a future export includes one.
            Messages = transcript.Messages
                .Where(message => !message.IsInternal)
                .Select(MapVisitorMessage)
                .ToList(),
            Agent = await BuildAgentForProfileAsync(profile, transcript.Session)
        };
    }

    public virtual async Task SubmitPostCloseRatingAsync(SubmitVisitorRatingInput input)
    {
        var profile = await _sessionRepository.FindByChatSessionIdAsync(input.ChatSessionId, includeDetails: false);
        if (profile == null || !await _access.IsOwningVisitorAsync(profile, input.VisitorToken))
        {
            throw new BusinessException(LiveChatErrorCodes.SessionNotFound);
        }

        profile.RecordVisitorRating(input.Rating, input.Comment);
        await _sessionRepository.UpdateAsync(profile, autoSave: true);
    }

    protected virtual LiveChatVisitorMessageDto MapVisitorMessage(ChatMessageDto message)
    {
        var copy = new LiveChatVisitorMessageDto
        {
            Id = message.Id,
            SessionId = message.SessionId,
            Body = message.Body,
            SenderKind = message.SenderKind,
            AnonymousVisitorId = message.AnonymousVisitorId,
            CreationTime = message.CreationTime,
            AttachmentFileIds = message.AttachmentFileIds?.ToList() ?? []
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

    protected virtual Task<LiveChatVisitorAgentDto> BuildAgentForInboxAsync(LiveChatInboxPolicy inbox)
    {
        if (inbox.AiEnabled && inbox.InitialHandoffMode == LiveChatInitialHandoffMode.StartWithAi)
        {
            return Task.FromResult(BuildAiVisitorAgent());
        }

        return BuildTeamAvailabilityAgentAsync();
    }

    protected virtual async Task<LiveChatVisitorAgentDto> BuildAgentForProfileAsync(
        LiveChatSessionProfile profile,
        ChatSessionDto? chatSession = null)
    {
        if (profile.HandoffMode == HandoffMode.Ai)
        {
            // Never use AssistantWorkspaceName as the visitor title (often "default").
            return BuildAiVisitorAgent();
        }

        if (profile.HandoffMode == HandoffMode.Waiting)
        {
            var inbox = await _inboxResolver.FindByIdAsync(profile.InboxId);
            if (inbox is { AiEnabled: true, InitialHandoffMode: LiveChatInitialHandoffMode.StartWithAi })
            {
                // The visitor hooshvare is the counterpart. Do not show the human team as
                // disconnected while that assistant owns the inbox (sufi-chain#576).
                return BuildAiVisitorAgent();
            }
        }

        if (profile.HandoffMode == HandoffMode.Operator && profile.AssignedOperatorId is Guid operatorId)
        {
            var displayName = await ResolveOperatorDisplayNameAsync(operatorId, chatSession);
            var statusMap = await _presenceService.GetEffectiveStatusMapAsync(new[] { operatorId });
            var status = statusMap.TryGetValue(operatorId, out var effective)
                ? effective
                : LiveChatOperatorPresenceStatus.Offline;

            return new LiveChatVisitorAgentDto
            {
                DisplayName = displayName,
                PresenceStatus = (int)status,
                IsAssignedOperator = true,
                IsAi = false
            };
        }

        return await BuildTeamAvailabilityAgentAsync();
    }

    /// <summary>
    /// Visitor counterpart is the AI assistant, which is available. Do not copy
    /// human-team Offline into the header (that reads as "nobody is here").
    /// </summary>
    protected virtual LiveChatVisitorAgentDto BuildAiVisitorAgent()
    {
        return new LiveChatVisitorAgentDto
        {
            DisplayName = Localize("LiveChat:Sender:Assistant"),
            PresenceStatus = (int)LiveChatOperatorPresenceStatus.Online,
            IsAssignedOperator = false,
            IsAi = true
        };
    }

    protected virtual async Task<LiveChatVisitorAgentDto> BuildTeamAvailabilityAgentAsync()
    {
        List<OperatorPresence> candidates;
        try
        {
            candidates = await _presenceRepository.GetPotentiallyOnlineAsync();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "LiveChat visitor presence lookup failed. Showing the team as offline.");
            candidates = [];
        }
        var now = Clock.Now;
        var bestStatus = LiveChatOperatorPresenceStatus.Offline;

        foreach (var row in candidates)
        {
            var effective = row.EffectiveStatus(now);
            if (effective == LiveChatOperatorPresenceStatus.Online)
            {
                bestStatus = LiveChatOperatorPresenceStatus.Online;
                break;
            }

            if (effective == LiveChatOperatorPresenceStatus.Away)
            {
                bestStatus = LiveChatOperatorPresenceStatus.Away;
            }
            else if (effective == LiveChatOperatorPresenceStatus.Busy &&
                     bestStatus == LiveChatOperatorPresenceStatus.Offline)
            {
                bestStatus = LiveChatOperatorPresenceStatus.Busy;
            }
        }

        return new LiveChatVisitorAgentDto
        {
            DisplayName = Localize("LiveChat:SupportTeam"),
            PresenceStatus = (int)bestStatus,
            IsAssignedOperator = false,
            IsAi = false
        };
    }

    protected virtual async Task<string> ResolveOperatorDisplayNameAsync(
        Guid operatorUserId,
        ChatSessionDto? chatSession)
    {
        var fromParticipant = chatSession?.Participants
            .FirstOrDefault(p =>
                p.UserId == operatorUserId &&
                p.ParticipantKind == ChatMessageSenderKind.Operator)
            ?.DisplayName;

        if (!string.IsNullOrWhiteSpace(fromParticipant))
        {
            return fromParticipant;
        }

        try
        {
            var user = await _userIntegrationService.FindByIdAsync(operatorUserId);
            if (user != null)
            {
                var name = $"{user.Name} {user.Surname}".Trim();
                if (!string.IsNullOrWhiteSpace(name))
                {
                    return name;
                }

                if (!string.IsNullOrWhiteSpace(user.UserName))
                {
                    return user.UserName;
                }
            }
        }
        catch (Exception exception)
        {
            _logger.LogDebug(
                exception,
                "LiveChat visitor could not resolve operator display name. OperatorUserId={OperatorUserId}",
                operatorUserId);
        }

        return Localize("LiveChat:Operator");
    }

    protected virtual string Localize(string key) => _localizer[key].Value;

    private static bool HasVisitorContactFields(StartVisitorSessionInput input) =>
        !string.IsNullOrWhiteSpace(input.FirstName)
        && !string.IsNullOrWhiteSpace(input.Surname)
        && !string.IsNullOrWhiteSpace(input.PhoneNumber);

    private async Task EnsureEmbedBindingAsync(LiveChatInboxPolicy inbox, string embedToken)
    {
        var site = LazyServiceProvider.LazyGetService<ILiveChatEmbeddingSite>();
        if (site is not { IsCaptured: true })
        {
            var tenantOnly = LiveChatEmbedBinding.Reject(
                CurrentTenant.Id,
                inbox.TenantId,
                embeddingOrigin: null,
                consoleHostOrigin: null,
                inbox.AllowedOrigins,
                tenantHostOrigins: null,
                requestHostIsConsoleOrTenant: true);
            if (tenantOnly != null)
            {
                LogEmbedRejection(embedToken, tenantOnly, inbox);
                throw new BusinessException(LiveChatErrorCodes.InboxNotFound);
            }

            return;
        }

        IReadOnlyList<string> tenantHosts = Array.Empty<string>();
        var frames = LazyServiceProvider.LazyGetService<ILiveChatPublicFrameOriginSource>();
        if (frames != null)
        {
            tenantHosts = await frames.GetOriginsAsync(inbox.TenantId);
        }

        var hostAllowed = LiveChatEmbedBinding.RequestHostIsConsoleOrTenantHost(
            site.RequestHostOrigin,
            site.ConsoleHostOrigin,
            tenantHosts);
        var reason = LiveChatEmbedBinding.Reject(
            CurrentTenant.Id,
            inbox.TenantId,
            site.Origin,
            site.ConsoleHostOrigin,
            inbox.AllowedOrigins,
            tenantHosts,
            hostAllowed);
        if (reason != null)
        {
            LogEmbedRejection(embedToken, reason, inbox);
            throw new BusinessException(LiveChatErrorCodes.InboxNotFound);
        }
    }

    private void LogEmbedRejection(string embedToken, string reason, LiveChatInboxPolicy? inbox)
    {
        var fingerprint = LiveChatEmbedRejectionLog.Fingerprint(embedToken);
        if (!LiveChatEmbedRejectionLog.TryBegin(fingerprint))
        {
            return;
        }

        var site = LazyServiceProvider.LazyGetService<ILiveChatEmbeddingSite>();
        _logger.LogWarning(
            "LiveChat embed rejected. Reason={Reason} TokenFingerprint={TokenFingerprint} InboxId={InboxId} InboxTenantId={InboxTenantId} RequestTenantId={RequestTenantId} EmbeddingHost={EmbeddingHost}",
            reason,
            fingerprint,
            inbox?.InboxId,
            inbox?.TenantId,
            CurrentTenant.Id,
            LiveChatEmbedRejectionLog.HostOnly(site?.Origin));
    }

    /// <summary>
    /// An anonymous visitor may open the public URL without the tenant cookie.
    /// The embed token still identifies the inbox, so contact and session writes use that tenant.
    /// </summary>
    private IDisposable BeginInboxTenant(LiveChatInboxPolicy inbox)
    {
        if (inbox.TenantId is not Guid tenantId || tenantId == CurrentTenant.Id)
        {
            return EmptyDisposable.Instance;
        }

        return CurrentTenant.Change(tenantId);
    }

    private sealed class EmptyDisposable : IDisposable
    {
        public static readonly EmptyDisposable Instance = new();

        public void Dispose()
        {
        }
    }
}
