using System.Globalization;
using System.Threading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using RequiresFeatureAttribute = SufiChain.SufiPlatform.Features.RequiresFeatureAttribute;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using SufiChain.SufiPlatform.Features;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// One Chat Agent turn. The directory picks the product agent and hooshvare.
/// Confirmation and publish approval are question cards. The runtime call is the draft.
/// </summary>
[Authorize(ChatPermissions.Inbox.User)]
[Authorize(AIHooshvarePermissions.Agents)]
[RequiresFeature(SufiAiHooshvaresFeatures.Enable, SufiAiHooshvaresFeatures.Agents, RequiresAll = true)]
public class ChatAgentOrchestratorAppService : SufiApplicationService, IChatAgentOrchestratorAppService
{
    public const string WorkerId = "chat-agent";

    protected IRepository<AgentRun, Guid> RunRepository { get; }
    protected IRepository<AgentHooshvareAddition, Guid> AdditionRepository { get; }
    protected IHooshvareDefinitionRepository DefinitionRepository { get; }
    protected HooshvareAvailabilityChecker AvailabilityChecker { get; }
    protected IHooshvareRuntimeAppService RuntimeAppService { get; }
    protected IChatQuestionCardAppService QuestionCards { get; }
    protected IChatMessageAppService Messages { get; }
    protected IMCPToolRegistry ToolRegistry { get; }
    protected IRepository<ChatAgentProfile, Guid> ProfileRepository { get; }
    protected IRepository<ChatAgentSkill, Guid> SkillRepository { get; }
    protected IRepository<ChatAgentDeskBinding, Guid> BindingRepository { get; }
    protected IRepository<ChatAgentCalendarLink, Guid> CalendarLinkRepository { get; }
    protected new IFeatureChecker FeatureChecker { get; }
    private readonly IHooshvareWorkspaceResolver _workspaces;
    private readonly ChatAgentDecisionPreflight _decisions;
    private readonly IAgentMemoryAppService _memory;
    private readonly ILogger<ChatAgentOrchestratorAppService> _logger;

    public ChatAgentOrchestratorAppService(
        IRepository<AgentRun, Guid> runRepository,
        IRepository<AgentHooshvareAddition, Guid> additionRepository,
        IHooshvareDefinitionRepository definitionRepository,
        HooshvareAvailabilityChecker availabilityChecker,
        IHooshvareRuntimeAppService runtimeAppService,
        IChatQuestionCardAppService questionCards,
        IChatMessageAppService messages,
        IMCPToolRegistry toolRegistry,
        IRepository<ChatAgentProfile, Guid> profileRepository,
        IRepository<ChatAgentSkill, Guid> skillRepository,
        IRepository<ChatAgentDeskBinding, Guid> bindingRepository,
        IRepository<ChatAgentCalendarLink, Guid> calendarLinkRepository,
        IFeatureChecker featureChecker,
        IHooshvareWorkspaceResolver workspaces,
        ChatAgentDecisionPreflight decisions,
        IAgentMemoryAppService memory,
        ILogger<ChatAgentOrchestratorAppService> logger)
    {
        RunRepository = runRepository;
        AdditionRepository = additionRepository;
        DefinitionRepository = definitionRepository;
        AvailabilityChecker = availabilityChecker;
        RuntimeAppService = runtimeAppService;
        QuestionCards = questionCards;
        Messages = messages;
        ToolRegistry = toolRegistry;
        ProfileRepository = profileRepository;
        SkillRepository = skillRepository;
        BindingRepository = bindingRepository;
        CalendarLinkRepository = calendarLinkRepository;
        FeatureChecker = featureChecker;
        _workspaces = workspaces;
        _decisions = decisions;
        LocalizationResource = typeof(AIHooshvareResource);
        _memory = memory;
        _logger = logger;
    }

    public virtual async Task<ChatAgentTurnResultDto> HandleUserMessageAsync(
        ChatAgentUserTurnInput input,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureAgentsEnabledAsync();
        var culture = ResolveCulture(input.Culture);
        var idempotencyKey = ChatAgentSessionKeys.Turn(input.SessionId, input.UserMessageId);
        var existing = await FindRunByIdempotencyAsync(idempotencyKey);
        if (existing != null)
        {
            return ResultFromExisting(existing);
        }

        return await DecideWithToolsAsync(input, idempotencyKey, culture, cancellationToken);
    }

    private async Task<ChatAgentTurnResultDto> DecideWithToolsAsync(
        ChatAgentUserTurnInput input,
        string idempotencyKey,
        string culture,
        CancellationToken cancellationToken)
    {
        string instructions = string.Empty;
        string? agentKey = null;
        if (input.AgentProfileId is Guid profileId)
        {
            var profile = await ProfileRepository.GetAsync(profileId);
            if (profile.IsPaused || profile.OwnerUserId != CurrentUser.Id)
            {
                throw new BusinessException(AIHooshvareErrorCodes.HooshvareDisabled);
            }

            instructions = profile.StandingInstructions;
            agentKey = profile.Key;
            profile.RememberSession(input.SessionId);
            await ProfileRepository.UpdateAsync(profile, autoSave: true);
        }

        agentKey ??= "home";

        var skills = CurrentUser.Id is Guid ownerId
            ? await SkillRepository.GetListAsync(skill =>
                skill.OwnerUserId == ownerId &&
                (skill.AgentProfileId == null || skill.AgentProfileId == input.AgentProfileId))
            : new List<ChatAgentSkill>();
        var historyPage = await Messages.GetListAsync(new GetChatMessageListInput
        {
            SessionId = input.SessionId,
            MaxResultCount = 100
        });
        var history = ChatAgentBehavior.WithoutRepeatedUserTail(
            historyPage.Items
                .OrderBy(message => message.CreationTime)
                .Select(message => new HooshvareChatMessageDto
                {
                    Role = message.SenderKind == ChatMessageSenderKind.Assistant ? "assistant" : "user",
                    Content = message.Body ?? string.Empty
                })
                .ToList(),
            input.Text);
        var tools = await ToolRegistry.GetInternalToolsAsync(cancellationToken);
        var toolNames = tools
            .Select(tool => tool.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        _logger.LogInformation(
            "Chat agent turn starting. SessionId={SessionId} InternalTools={ToolCount}",
            input.SessionId,
            toolNames.Count);
        var bindingText = await BeginDeskScopeAsync(input.AgentProfileId);
        var cmsMemory = await ReadCmsMemoryAsync(agentKey);
        var systemText = ChatAgentPlatformMap.Describe(toolNames)
            + Environment.NewLine
            + Environment.NewLine
            + ChatAgentBehavior.Preamble(culture, instructions, SkillCatalog(skills))
            + bindingText
            + cmsMemory;
        HooshvareToolSession.SessionId = input.SessionId;
        HooshvareToolSession.UserText = input.Text;
        HooshvareToolSession.AgentProfileId = input.AgentProfileId;
        HooshvareToolSession.AgentKey = agentKey;
        HooshvareToolSession.BeginToolTrace();
        HooshvareRuntimeResultDto reply;
        List<string>? pendingChoices = null;
        try
        {
            try
            {
                var openCards = await QuestionCards.GetBySessionAsync(input.SessionId);
                var openCardIds = openCards.Where(card => !card.IsAnswered).Select(card => card.Id).ToHashSet();
                if (ChatAgentBehavior.IsPlainReply(input.Text))
                {
                    _logger.LogInformation(
                        "Chat agent plain reply. Skipping tools. SessionId={SessionId}",
                        input.SessionId);
                    reply = await CompleteTurnAsync(
                        input,
                        history,
                        systemText,
                        toolNames,
                        suppressTools: true,
                        cancellationToken);
                }
                else
                {
                var decision = await DecideModeAsync(input, culture, cancellationToken);
                    if (decision.AskLabels.Count >= 2)
                    {
                        reply = new HooshvareRuntimeResultDto { Message = Say(ChatAgentBehavior.ChooseOneKey) };
                        pendingChoices = decision.AskLabels.Select(Say).ToList();
                    }
                    else
                    {
                        var turnTools = decision.FullCatalog
                            ? toolNames
                            : ChatAgentBehavior.ToolsForArea(toolNames, decision.Area).ToList();
                        var turnText = systemText;
                        if (!decision.FullCatalog && decision.Area != null)
                        {
                            turnText = ChatAgentPlatformMap.Describe(turnTools)
                                + Environment.NewLine
                                + Environment.NewLine
                                + ChatAgentBehavior.Preamble(culture, instructions, SkillCatalog(skills))
                                + bindingText
                                + cmsMemory
                                + Environment.NewLine
                                + "This turn uses only the " + decision.Area + " tools.";
                        }

                        if (decision.AnswerOnly)
                        {
                            turnText += Environment.NewLine
                                + "No tool on this turn. Answer from the conversation. Do not say something was saved.";
                        }

                        reply = await CompleteTurnAsync(
                            input,
                            history,
                            turnText,
                            turnTools,
                            suppressTools: decision.AnswerOnly,
                            cancellationToken);
                        if (WroteThisTurn())
                        {
                            reply.Message = ChatAgentBehavior.WithoutFollowUpQuestion(reply.Message);
                        }

                        if (!decision.AnswerOnly)
                        {
                            reply = await EnforceToolUseAsync(input, history, turnText, turnTools, reply, openCardIds, cancellationToken);
                            if (WroteThisTurn())
                            {
                                reply.Message = ChatAgentBehavior.WithoutFollowUpQuestion(reply.Message);
                            }
                        }
                    }
                }

                if (pendingChoices == null && ChatAgentBehavior.NeedsChoiceButtons(input.Text, reply.Message))
                {
                    var cardsAfter = await QuestionCards.GetBySessionAsync(input.SessionId);
                    var posted = cardsAfter.Any(card => !card.IsAnswered && !openCardIds.Contains(card.Id));
                    var labels = ChatAgentBehavior.ChoiceLabels(reply.Message);
                    if (!posted && labels.Count >= 2)
                    {
                        reply.Message = ChatAgentBehavior.WithoutMenu(reply.Message);
                        if (string.IsNullOrWhiteSpace(reply.Message))
                        {
                            reply.Message = Say(ChatAgentBehavior.ChooseOneKey);
                        }
                        pendingChoices = labels.ToList();
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                if (HooshvareToolSession.PendingConfirmation != null)
                {
                    _logger.LogWarning(
                        exception,
                        "Chat agent write tool paused before a reply. SessionId={SessionId} Tool={Tool}",
                        input.SessionId,
                        HooshvareToolSession.PendingConfirmation);
                    reply = new HooshvareRuntimeResultDto
                    {
                        Message = Say(ChatAgentBehavior.ConfirmActionKey)
                    };
                }
                else if (HooshvareToolSession.RanAny())
                {
                    _logger.LogWarning(
                        exception,
                        "Chat agent tool ran but the model returned no text. SessionId={SessionId}",
                        input.SessionId);
                    reply = new HooshvareRuntimeResultDto
                    {
                        Message = Say(ChatAgentBehavior.ToolFinishedKey)
                    };
                }
                else
                {
                    _logger.LogWarning(
                        exception,
                        "Chat agent tool call failed for session {SessionId}; answering without MCP tools",
                        input.SessionId);
                    reply = await CompleteTurnAsync(
                        input,
                        history,
                        systemText + " Tools are unavailable this turn. Say that the action was not done. Do not say a form, record, or message was saved.",
                        toolNames,
                        suppressTools: true,
                        cancellationToken);
                }
            }

            var pendingTool = HooshvareToolSession.TakePendingConfirmation();
            if (!string.IsNullOrWhiteSpace(pendingTool))
            {
                _logger.LogInformation(
                    "Chat agent confirmation card. SessionId={SessionId} Tool={Tool}",
                    input.SessionId,
                    pendingTool);
                await SaveTranscriptAsync(input, null);
                var card = await QuestionCards.RaiseAsync(new RaiseChatQuestionCardInput
                {
                    SessionId = input.SessionId,
                    Prompt = Say(ChatAgentBehavior.ConfirmActionKey),
                    Kind = ChatQuestionCardKind.YesNo,
                    Culture = culture
                });
                var paused = NewRun(input.Text, ProductAgentKeys.Chat, idempotencyKey, ChatAgentTurnKind.AwaitApproval);
                paused.SuspendForQuestion("tool:" + pendingTool, card.Id.ToString("D"), Clock.Now, GuidGenerator);
                await SaveAsync(paused, insert: true);
                return new ChatAgentTurnResultDto
                {
                    QuestionPosted = true,
                    ProductAgentKey = ProductAgentKeys.Chat,
                    RuntimeInvoked = true
                };
            }

            reply.Message = ChatAgentBehavior.WithReviewLink(
                reply.Message,
                HooshvareToolSession.CmsPageId,
                Say(ChatAgentBehavior.ReviewKey));
            await RememberCmsAsync(agentKey, input.Text);
            await SaveTranscriptAsync(input, reply.Message);
            if (pendingChoices is { Count: >= 2 })
            {
                await QuestionCards.RaiseAsync(new RaiseChatQuestionCardInput
                {
                    SessionId = input.SessionId,
                    Prompt = Say(ChatAgentBehavior.ChooseOneKey),
                    Kind = ChatQuestionCardKind.Choice,
                    Replies = pendingChoices
                        .Select(label => new ChatQuestionReplyInput { Value = label, Label = label })
                        .ToList()
                });
            }
        }
        finally
        {
            HooshvareToolSession.SessionId = null;
            HooshvareToolSession.UserText = null;
            HooshvareToolSession.AgentProfileId = null;
            HooshvareToolSession.ClearToolTrace();
            ChatAgentDeskScope.Clear();
        }

        var run = NewRun(input.Text, ProductAgentKeys.Chat, idempotencyKey, ChatAgentTurnKind.Direct);
        Finish(run, reply.Message);
        await SaveAsync(run, insert: true);
        var cards = await QuestionCards.GetBySessionAsync(input.SessionId);
        return new ChatAgentTurnResultDto
        {
            AssistantBody = reply.Message,
            QuestionPosted = cards.Any(card => !card.IsAnswered),
            ProductAgentKey = ProductAgentKeys.Chat,
            RuntimeInvoked = true,
            InputTokens = reply.InputTokens,
            OutputTokens = reply.OutputTokens,
            TotalTokens = reply.TotalTokens,
            ProviderName = reply.Model,
            WorkspaceName = reply.WorkspaceName
        };
    }

    private async Task<ChatAgentDecision> DecideModeAsync(
        ChatAgentUserTurnInput input,
        string culture,
        CancellationToken cancellationToken)
    {
        try
        {
            var workspace = await _workspaces.ResolveAsync(Guid.Empty, cancellationToken);
            var decision = await _decisions.TryAsync(
                workspace.WorkspaceId,
                input.Text,
                input.AgentProfileId,
                ChatAgentDeskScope.ProjectId,
                culture,
                cancellationToken);
            _logger.LogInformation(
                "Chat agent decision. SessionId={SessionId} Mode={Mode} Area={Area}",
                input.SessionId,
                decision.Mode,
                decision.Area);
            return decision;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogInformation(
                exception,
                "Desk decision model skipped. SessionId={SessionId}",
                input.SessionId);
            return ChatAgentDecision.Full;
        }
    }

    private async Task<string> BeginDeskScopeAsync(Guid? agentProfileId)
    {
        if (CurrentUser.Id is not Guid ownerId)
        {
            ChatAgentDeskScope.Clear();
            return string.Empty;
        }

        var bindings = await BindingRepository.GetListAsync(binding =>
            binding.OwnerUserId == ownerId && binding.AgentProfileId == agentProfileId);
        var links = await CalendarLinkRepository.GetListAsync(link =>
            link.OwnerUserId == ownerId && link.AgentProfileId == agentProfileId);
        var projectId = bindings.FirstOrDefault()?.HelpDeskProjectId;
        ChatAgentDeskScope.Begin(projectId, links.Select(link => link.CalendarId));
        var project = projectId?.ToString("D") ?? "none";
        var calendars = links.Count == 0
            ? "none"
            : string.Join(", ", links.Select(link => link.CalendarId.ToString("D")));
        return Environment.NewLine
            + "This agent has one helpdesk project id: " + project + ". "
            + "Pass that projectId on helpdesk ticket and board tools. Do not use another project. "
            + "Linked calendar ids: " + calendars + ". "
            + "Create, move, and cancel events only on those calendars.";
    }

    private Task<HooshvareRuntimeResultDto> CompleteTurnAsync(
        ChatAgentUserTurnInput input,
        List<HooshvareChatMessageDto> history,
        string systemText,
        List<string> toolNames,
        bool suppressTools,
        CancellationToken cancellationToken)
    {
        return RuntimeAppService.CompleteAgentTurnAsync(new ChatAgentDirectTurnRequestDto
        {
            Message = input.Text,
            ConversationHistory = history,
            SystemText = systemText,
            McpToolNames = suppressTools ? new List<string>() : toolNames,
            SessionId = input.SessionId,
            SuppressMcpTools = suppressTools,
            ModelConfigurationId = input.ModelConfigurationId,
            ReasoningEffort = input.ReasoningEffort,
            ProgressTurnId = input.ProgressTurnId
        }, cancellationToken);
    }

    private async Task<HooshvareRuntimeResultDto> EnforceToolUseAsync(
        ChatAgentUserTurnInput input,
        List<HooshvareChatMessageDto> history,
        string systemText,
        List<string> toolNames,
        HooshvareRuntimeResultDto reply,
        HashSet<Guid> openCardIds,
        CancellationToken cancellationToken)
    {
        string? retry = null;

        if (ChatAgentBehavior.NeedsChoiceButtons(input.Text, reply.Message))
        {
            var cardsAfter = await QuestionCards.GetBySessionAsync(input.SessionId);
            var posted = cardsAfter.Any(card => !card.IsAnswered && !openCardIds.Contains(card.Id));
            if (!posted)
            {
                retry = ChatAgentBehavior.ChoiceRetryInstruction;
            }
        }

        if (retry == null)
        {
            return reply;
        }

        _logger.LogInformation(
            "Chat agent retrying without a required tool. SessionId={SessionId}",
            input.SessionId);
        var retried = await CompleteTurnAsync(input, history, systemText + retry, toolNames, suppressTools: false, cancellationToken);
        AddUsage(retried, reply);
        return retried;
    }

    private static bool WroteThisTurn()
    {
        return HooshvareToolSession.Ran("calendar.create_event")
            || HooshvareToolSession.Ran("helpdesk.create_ticket")
            || HooshvareToolSession.Ran("agent.save_routine")
            || ChatAgentBehavior.CmsWriteRan();
    }

    private static void AddUsage(HooshvareRuntimeResultDto target, HooshvareRuntimeResultDto earlier)
    {
        target.InputTokens = (target.InputTokens ?? 0) + (earlier.InputTokens ?? 0);
        target.OutputTokens = (target.OutputTokens ?? 0) + (earlier.OutputTokens ?? 0);
        target.TotalTokens = (target.TotalTokens ?? 0) + (earlier.TotalTokens ?? 0);
    }

    private static IEnumerable<string> SkillCatalog(IEnumerable<ChatAgentSkill> skills)
    {
        return skills.Select(skill => skill.Name + ": " + skill.WhenToUse);
    }

    private async Task<string> ReadCmsMemoryAsync(string? agentKey)
    {
        if (string.IsNullOrWhiteSpace(agentKey) || CurrentUser.Id is not Guid userId)
        {
            return string.Empty;
        }

        try
        {
            var hits = await _memory.RetrieveAsync(
                AgentMemorySubjectKinds.ChatAgent,
                AgentMemorySubjectKinds.DeskSubjectId(userId, agentKey),
                exactKey: null);
            var lines = hits
                .Select(hit => hit.Text)
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .Take(12)
                .ToList();
            return lines.Count == 0
                ? string.Empty
                : Environment.NewLine + "Memory for this agent, from earlier conversations:" + Environment.NewLine + string.Join(Environment.NewLine, lines);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "CMS memory was not read for agent {AgentKey}", agentKey);
            return string.Empty;
        }
    }

    private async Task RememberCmsAsync(string? agentKey, string? userText)
    {
        if (string.IsNullOrWhiteSpace(agentKey)
            || !ChatAgentBehavior.CmsWriteRan()
            || HooshvareToolSession.CmsPageId is not Guid pageId
            || CurrentUser.Id is not Guid userId)
        {
            return;
        }

        var key = "cms.page." + pageId.ToString("N");
        var value = (userText ?? string.Empty).Trim() + " " + ChatAgentBehavior.ReviewPath(pageId);
        var subjectId = AgentMemorySubjectKinds.DeskSubjectId(userId, agentKey);
        try
        {
            var existing = await _memory.RetrieveAsync(AgentMemorySubjectKinds.ChatAgent, subjectId, key);
            var hit = existing.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase));
            if (hit == null)
            {
                await _memory.RecordFactAsync(new RecordAgentMemoryFactInput
                {
                    SubjectKind = AgentMemorySubjectKinds.ChatAgent,
                    SubjectId = subjectId,
                    Key = key,
                    Value = value.Trim(),
                    Provenance = "cms",
                    Confidence = 1
                });
            }
            else
            {
                await _memory.UpdateFactAsync(hit.Id, value.Trim());
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "CMS memory was not saved for agent {AgentKey}", agentKey);
        }
    }

    private async Task SaveTranscriptAsync(ChatAgentUserTurnInput input, string? assistantBody)
    {
        await Messages.SendAsync(new SendChatMessageInput
        {
            SessionId = input.SessionId,
            Body = input.Text,
            SenderKind = ChatMessageSenderKind.Operator,
            AccessMode = AccessMode.Internal,
            ClientMessageId = input.UserMessageId
        });
        if (string.IsNullOrWhiteSpace(assistantBody))
        {
            return;
        }

        await Messages.SendAsync(new SendChatMessageInput
        {
            SessionId = input.SessionId,
            Body = assistantBody,
            SenderKind = ChatMessageSenderKind.Assistant,
            AccessMode = AccessMode.Internal
        });
    }

    public virtual async Task<ChatAgentTurnResultDto> ContinueAsync(ChatAgentContinueInput input)
    {
        await EnsureAgentsEnabledAsync();
        var culture = ResolveCulture(input.Culture);
        var messageKey = input.MessageId.ToString("D");
        var runs = await RunRepository.GetListAsync(
            run => run.PendingApprovalIdempotencyKey == messageKey,
            includeDetails: true);
        var run = runs.FirstOrDefault(item => item.Status == AgentRunStatus.Suspended) ?? runs.FirstOrDefault();
        if (run == null || !ChatAgentSessionKeys.TryReadSession(run.RequestIdempotencyKey, out var sessionId))
        {
            return new ChatAgentTurnResultDto();
        }

        if (run.Status != AgentRunStatus.Suspended)
        {
            return ResultFromExisting(run);
        }

        var correlation = run.PendingApprovalToolName ?? string.Empty;
        var pageId = ChatAgentAudit.TryReadDraftOrPage(
            run.AuditTrail.LastOrDefault(entry => entry.Action == ChatAgentAudit.Asked)?.Detail);

        if (!input.Accepted)
        {
            run.ApprovePending(Clock.Now, GuidGenerator);
            var declined = Say(ChatAgentBehavior.DeclinedKey);
            Finish(run, declined);
            run.RecordAudit(ChatAgentAudit.Refused, declined, Clock.Now, GuidGenerator);
            await RunRepository.UpdateAsync(run, autoSave: true);
            return new ChatAgentTurnResultDto
            {
                AssistantBody = declined,
                ProductAgentKey = run.RoutedAgentKey,
                MissReason = ChatAgentMissReason.NotOnAllowlist
            };
        }

        // Claim before executing so a parallel decision cannot run the same confirmation twice.
        LiveAgentRunResume.ClaimApproval(run, Clock.Now, GuidGenerator);
        await RunRepository.UpdateAsync(run, autoSave: true);

        if (correlation.StartsWith("tool:", StringComparison.Ordinal))
        {
            return await ResumeConfirmedToolAsync(run, sessionId, correlation["tool:".Length..], culture);
        }

        if (correlation.StartsWith("confirm:", StringComparison.Ordinal))
        {
            var hooshvareKey = correlation.Substring("confirm:".Length);
            run.RecordAudit(ChatAgentAudit.Confirmed, hooshvareKey, Clock.Now, GuidGenerator);
        }

        var confirmed = run.AuditTrail
            .Where(entry => entry.Action == ChatAgentAudit.Confirmed && !string.IsNullOrWhiteSpace(entry.Detail))
            .Select(entry => entry.Detail!)
            .ToHashSet(StringComparer.Ordinal);
        var request = await BuildRequestAsync(
            run.Request,
            culture,
            pageId,
            publishApproved: correlation.StartsWith("approve:", StringComparison.Ordinal),
            confirmed,
            run.RoutedAgentKey);
        var plan = ChatAgentTurnPlanner.Plan(request);
        return await ApplyPlanAsync(run, plan, sessionId, run.Request, culture, pageId, insert: false);
    }

    private async Task<ChatAgentTurnResultDto> ApplyPlanAsync(
        AgentRun run,
        ChatAgentTurnPlan plan,
        Guid sessionId,
        string text,
        string culture,
        string? pageId,
        bool insert,
        CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.Id ?? run.UserId;
        switch (plan.Kind)
        {
            case ChatAgentTurnKind.Confirm:
            case ChatAgentTurnKind.AwaitApproval:
                var posted = await PostQuestionAsync(sessionId, plan, culture);
                run.SuspendForQuestion(plan.Question!.CorrelationKey, posted.Id.ToString("D"), Clock.Now, GuidGenerator);
                run.RecordAudit(
                    ChatAgentAudit.Asked,
                    ChatAgentAudit.Detail(userId, plan.ProductAgentKey, plan.HooshvareKey, pageId),
                    Clock.Now,
                    GuidGenerator);
                await SaveAsync(run, insert);
                return new ChatAgentTurnResultDto
                {
                    QuestionPosted = true,
                    ProductAgentKey = plan.ProductAgentKey,
                    HooshvareKey = plan.HooshvareKey
                };

            case ChatAgentTurnKind.Miss:
                _logger.LogInformation(
                    "Chat agent miss. Reason={Reason} TenantId={TenantId} UserId={UserId} SessionId={SessionId}",
                    plan.MissReason,
                    CurrentTenant.Id,
                    userId,
                    sessionId);
                Finish(run, plan.Message);
                run.RecordAudit(
                    ChatAgentAudit.Miss,
                    ChatAgentAudit.Detail(userId, plan.ProductAgentKey, plan.HooshvareKey, pageId),
                    Clock.Now,
                    GuidGenerator);
                await SaveAsync(run, insert);
                return new ChatAgentTurnResultDto
                {
                    AssistantBody = plan.Message,
                    MissReason = plan.MissReason,
                    ProductAgentKey = plan.ProductAgentKey,
                    HooshvareKey = plan.HooshvareKey
                };

            case ChatAgentTurnKind.Refused:
                _logger.LogInformation(
                    "Chat agent refused a hooshvare. Reason={Reason} TenantId={TenantId} UserId={UserId} SessionId={SessionId} HooshvareKey={HooshvareKey}",
                    plan.MissReason,
                    CurrentTenant.Id,
                    userId,
                    sessionId,
                    plan.HooshvareKey);
                Finish(run, plan.Message);
                run.RecordAudit(
                    ChatAgentAudit.Refused,
                    ChatAgentAudit.Detail(userId, plan.ProductAgentKey, plan.HooshvareKey, pageId),
                    Clock.Now,
                    GuidGenerator);
                await SaveAsync(run, insert);
                return new ChatAgentTurnResultDto
                {
                    AssistantBody = plan.Message,
                    MissReason = plan.MissReason,
                    ProductAgentKey = plan.ProductAgentKey,
                    HooshvareKey = plan.HooshvareKey
                };

            default:
                var reply = await CallRuntimeAsync(plan, sessionId, text, cancellationToken);
                var draftOrPage = reply.SessionId?.ToString("D") ?? pageId;
                Finish(run, reply.Message);
                run.RecordAudit(
                    ChatAgentAudit.Asked,
                    ChatAgentAudit.Detail(userId, plan.ProductAgentKey, plan.HooshvareKey, pageId),
                    Clock.Now,
                    GuidGenerator);
                run.RecordAudit(
                    ChatAgentAudit.Executed,
                    ChatAgentAudit.Detail(userId, plan.ProductAgentKey, plan.HooshvareKey, draftOrPage),
                    Clock.Now,
                    GuidGenerator);
                await SaveAsync(run, insert);
                return new ChatAgentTurnResultDto
                {
                    AssistantBody = reply.Message,
                    ProductAgentKey = plan.ProductAgentKey,
                    HooshvareKey = plan.HooshvareKey,
                    DraftOrPageId = draftOrPage,
                    RuntimeInvoked = true,
                    InputTokens = reply.InputTokens,
                    OutputTokens = reply.OutputTokens,
                    TotalTokens = reply.TotalTokens ?? (reply.InputTokens ?? 0) + (reply.OutputTokens ?? 0),
                    ProviderName = reply.Model,
                    WorkspaceName = reply.WorkspaceName
                };
        }
    }

    private async Task<HooshvareRuntimeResultDto> CallRuntimeAsync(
        ChatAgentTurnPlan plan,
        Guid sessionId,
        string text,
        CancellationToken cancellationToken)
    {
        var definitions = await DefinitionRepository.GetListAsync();
        var definition = definitions.FirstOrDefault(item =>
            string.Equals(item.Key, plan.HooshvareKey, StringComparison.Ordinal));
        if (definition == null)
        {
            throw new BusinessException(AIHooshvareErrorCodes.HooshvareNotFound)
                .WithData("Key", plan.HooshvareKey ?? string.Empty);
        }

        return await RuntimeAppService.SendAsync(new HooshvareRuntimeRequestDto
        {
            HooshvareId = definition.Id,
            Message = string.IsNullOrWhiteSpace(text) ? plan.Message ?? "-" : text,
            SessionId = sessionId,
            PersistChatSession = false,
            MetadataJson = plan.MetadataJson
        }, cancellationToken);
    }

    private async Task<ChatMessageDto> PostQuestionAsync(Guid sessionId, ChatAgentTurnPlan plan, string culture)
    {
        var question = plan.Question ?? throw new BusinessException(AIHooshvareErrorCodes.AgentQuestionMissing);
        return await QuestionCards.RaiseAsync(new RaiseChatQuestionCardInput
        {
            SessionId = sessionId,
            Prompt = question.Prompt,
            Kind = question.Kind switch
            {
                ChatAgentQuestionKind.Choice => ChatQuestionCardKind.Choice,
                ChatAgentQuestionKind.YesNo => ChatQuestionCardKind.YesNo,
                _ => ChatQuestionCardKind.FreeText
            },
            Culture = culture,
            AllowCustomAnswer = question.Kind == ChatAgentQuestionKind.FreeText,
            Replies = question.Options
                .Select(option => new ChatQuestionReplyInput { Value = option.Value, Label = option.Label })
                .ToList()
        });
    }

    private async Task<ChatAgentTurnRequest> BuildRequestAsync(
        string? text,
        string culture,
        string? pageId,
        bool publishApproved,
        IReadOnlySet<string> confirmed,
        string? routedAgentKey)
    {
        var definitions = await DefinitionRepository.GetListAsync();
        var hooshvares = new List<AgentCatalogHooshvare>();
        var features = new HashSet<string>(StringComparer.Ordinal)
        {
            SufiAiHooshvaresFeatures.Agents
        };
        foreach (var definition in definitions)
        {
            if (string.IsNullOrWhiteSpace(definition.Key))
            {
                continue;
            }

            var available = await AvailabilityChecker.IsAvailableAsync(definition);
            if (available && !string.IsNullOrWhiteSpace(definition.RequiredFeatureName))
            {
                features.Add(definition.RequiredFeatureName);
            }

            hooshvares.Add(new AgentCatalogHooshvare
            {
                Key = definition.Key,
                SourceModule = definition.SourceModule,
                Kind = definition.Kind,
                RequiredFeatureName = definition.RequiredFeatureName,
                IsEnabled = available
            });
        }

        var additions = await AdditionRepository.GetListAsync();
        var body = text ?? string.Empty;
        return new ChatAgentTurnRequest
        {
            Text = body,
            Culture = culture,
            CmsProductEnabled = await FeatureChecker.IsEnabledAsync(ChatAgentTurnPlanner.CmsEnableFeature)
                && await FeatureChecker.IsEnabledAsync(ChatAgentTurnPlanner.CmsHooshvareFeature),
            RequestedHooshvareKey = ChatAgentTurnPlanner.IsBanner(body) ? null : MentionedKey(body, hooshvares),
            RoutedAgentKey = routedAgentKey,
            PublishApproved = publishApproved,
            PageId = pageId,
            EnabledFeatures = features,
            Permissions = new HashSet<string>(StringComparer.Ordinal),
            ConfirmedHooshvareKeys = confirmed,
            Hooshvares = hooshvares,
            Additions = additions
        };
    }

    private static string? MentionedKey(string text, IReadOnlyList<AgentCatalogHooshvare> hooshvares)
    {
        return hooshvares
            .Select(item => item.Key)
            .Where(key => !string.Equals(key, PlatformHooshvareKeys.ChatHomeAgent, StringComparison.Ordinal))
            .OrderByDescending(key => key.Length)
            .FirstOrDefault(key => text.Contains(key, StringComparison.OrdinalIgnoreCase));
    }

    private async Task EnsureAgentsEnabledAsync()
    {
        if (!await FeatureChecker.IsEnabledAsync(SufiAiHooshvaresFeatures.Agents))
        {
            throw new BusinessException(AIHooshvareErrorCodes.AgentNotInPlan)
                .WithData("Feature", SufiAiHooshvaresFeatures.Agents);
        }
    }

    private async Task<ChatAgentTurnResultDto> ResumeConfirmedToolAsync(
        AgentRun run,
        Guid sessionId,
        string toolName,
        string culture)
    {
        _logger.LogInformation(
            "Chat agent confirmed tool. SessionId={SessionId} Tool={Tool}",
            sessionId,
            toolName);
        HooshvareToolSession.SessionId = sessionId;
        HooshvareToolSession.BeginToolTrace();
        HooshvareToolSession.GrantWrites();
        try
        {
            var historyPage = await Messages.GetListAsync(new GetChatMessageListInput
            {
                SessionId = sessionId,
                MaxResultCount = 100
            });
            var history = historyPage.Items
                .OrderBy(message => message.CreationTime)
                .Select(message => new HooshvareChatMessageDto
                {
                    Role = message.SenderKind == ChatMessageSenderKind.Assistant ? "assistant" : "user",
                    Content = message.Body ?? string.Empty
                })
                .ToList();
            var tools = await ToolRegistry.GetInternalToolsAsync();
            var toolNames = tools
                .Select(tool => tool.Name)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var reply = await CompleteTurnAsync(
                new ChatAgentUserTurnInput
                {
                    SessionId = sessionId,
                    Text = run.Request,
                    Culture = culture
                },
                history,
                "The user confirmed " + toolName + ". Call that tool now, then say what happened in their language (" + culture + ").",
                toolNames,
                suppressTools: false,
                CancellationToken.None);
            Finish(run, reply.Message);
            await RunRepository.UpdateAsync(run, autoSave: true);
            return new ChatAgentTurnResultDto
            {
                AssistantBody = reply.Message,
                ProductAgentKey = run.RoutedAgentKey,
                RuntimeInvoked = true,
                InputTokens = reply.InputTokens,
                OutputTokens = reply.OutputTokens,
                TotalTokens = reply.TotalTokens,
                ProviderName = reply.Model,
                WorkspaceName = reply.WorkspaceName
            };
        }
        finally
        {
            HooshvareToolSession.SessionId = null;
            HooshvareToolSession.ClearToolTrace();
        }
    }

    private AgentRun NewRun(string? request, string? agentKey, string idempotencyKey, ChatAgentTurnKind kind)
    {
        var stepKind = kind == ChatAgentTurnKind.Direct ? AgentRunStepKind.LlmCall : AgentRunStepKind.ToolCall;
        return new AgentRun(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            CurrentUser.Id,
            string.IsNullOrWhiteSpace(request) ? "-" : request.Trim(),
            string.IsNullOrWhiteSpace(agentKey) ? ProductAgentKeys.Chat : agentKey,
            stepCount: 1,
            maxRetries: 0,
            GuidGenerator,
            idempotencyKey,
            new[] { stepKind });
    }

    private void Finish(AgentRun run, string? result)
    {
        try
        {
            var token = run.AcquireLease(WorkerId);
            var stored = Fit(result);
            if (!run.CompleteStep(1, stored, WorkerId, token, Clock.Now, GuidGenerator))
            {
                throw new BusinessException(AIHooshvareErrorCodes.AgentRunNotSuspended);
            }
        }
        catch (Exception ex) when (ex is not BusinessException and not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Chat agent audit was not recorded. The reply is kept.");
        }
    }

    private async Task SaveAsync(AgentRun run, bool insert)
    {
        try
        {
            if (insert)
            {
                await RunRepository.InsertAsync(run, autoSave: true);
                return;
            }

            await RunRepository.UpdateAsync(run, autoSave: true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Chat agent run was not saved. The reply is kept.");
        }
    }

    private async Task<AgentRun?> FindRunByIdempotencyAsync(string idempotencyKey)
    {
        var runs = await RunRepository.GetListAsync(
            run => run.RequestIdempotencyKey == idempotencyKey,
            includeDetails: true);
        return runs.FirstOrDefault();
    }

    private static ChatAgentTurnResultDto ResultFromExisting(AgentRun run)
    {
        if (run.Status == AgentRunStatus.Suspended)
        {
            return new ChatAgentTurnResultDto
            {
                QuestionPosted = true,
                ProductAgentKey = run.RoutedAgentKey
            };
        }

        return new ChatAgentTurnResultDto
        {
            AssistantBody = run.Outcome,
            ProductAgentKey = run.RoutedAgentKey
        };
    }

    private static string ResolveCulture(string? culture)
    {
        if (!string.IsNullOrWhiteSpace(culture))
        {
            return culture.Trim();
        }

        var current = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return string.IsNullOrWhiteSpace(current) ? "fa" : current;
    }

    private string Say(string key) => L[key].Value;

    private static string Fit(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Length <= AgentFoundationsConsts.MaxStepResultLength
            ? value
            : value.Substring(0, AgentFoundationsConsts.MaxStepResultLength);
    }
}
