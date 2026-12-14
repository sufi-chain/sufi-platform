using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Questions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;

public class BotConversationOrchestrator : ChatBotAppService, IBotConversationOrchestrator, IBotChannelUpdateHandler
{
    protected IBotChannelResolver ChannelResolver { get; }
    protected IBotDefinitionRepository DefinitionRepository { get; }
    protected IBotIntakeFlowRepository FlowRepository { get; }
    protected IBotSessionStateRepository SessionRepository { get; }
    protected IChatIntegrationService Chat { get; }
    protected IChatBotChannelBridge ChatBridge { get; }
    protected IEnumerable<IFormQuestionCatalogReader> FormReaders { get; }
    protected IChatBotAiReplyService AiReplies { get; }

    private string? _assistantReply;

    public BotConversationOrchestrator(
        IBotChannelResolver channelResolver,
        IBotDefinitionRepository definitionRepository,
        IBotIntakeFlowRepository flowRepository,
        IBotSessionStateRepository sessionRepository,
        IChatIntegrationService chat,
        IChatBotChannelBridge chatBridge,
        IEnumerable<IFormQuestionCatalogReader> formReaders,
        IChatBotAiReplyService aiReplies)
    {
        ChannelResolver = channelResolver;
        DefinitionRepository = definitionRepository;
        FlowRepository = flowRepository;
        SessionRepository = sessionRepository;
        Chat = chat;
        ChatBridge = chatBridge;
        FormReaders = formReaders;
        AiReplies = aiReplies;
    }

    [AllowAnonymous]
    public virtual async Task<PublicBotTurnDto> StartAsync(StartPublicBotInput input)
    {
        await CheckEnabledAsync();
        if (input.Mode == QuestionRunMode.AgentDriven)
        {
            throw new BusinessException(ChatBotErrorCodes.IntakeFlowInvalid)
                .WithData("reason", "AgentModeRequiresManage");
        }

        var binding = await RequireBindingAsync(input.BindingKey);
        var definition = await RequireDefinitionAsync(binding.BotDefinitionId);
        if (input.ChatSessionId.HasValue)
        {
            var existing = await SessionRepository.FindByChatSessionIdAsync(input.ChatSessionId.Value);
            if (existing != null && existing.BotDefinitionId == definition.Id)
            {
                existing.EnsureCaller(CurrentUser.Id, input.AnonymousVisitorId);
                return await BuildTurnAsync(existing, definition, binding.Presentation, existing.AnonymousVisitorId);
            }
        }

        var script = await BuildScriptAsync(definition, input.Mode, input.FormDefinitionId, null);
        var flow = await MaterializeAsync(definition, script);
        var visitorId = string.IsNullOrWhiteSpace(input.AnonymousVisitorId)
            ? GuidGenerator.Create().ToString("N")
            : input.AnonymousVisitorId.Trim();
        var chatSession = await Chat.CreateSessionAsync(new CreateChatSessionInput
        {
            Title = definition.Name,
            AccessMode = ParseAccess(definition.DefaultAccessMode),
            ConversationKind = ParseKind(definition.DefaultConversationKind),
            ChannelOrigin = binding.Presentation == BotPresentation.StepFlow ? ChannelOrigin.Web : ChannelOrigin.Widget,
            ExternalOrchestration = true,
            AnonymousVisitorId = visitorId,
            Participants = new List<AddChatParticipantInput>
            {
                new()
                {
                    AnonymousVisitorId = visitorId,
                    ParticipantKind = ChatMessageSenderKind.Visitor,
                    DisplayName = definition.Name
                }
            }
        });
        await ChatBridge.LinkChatBotAsync(chatSession.Id, definition.Id, input.Mode.ToString(), input.FormDefinitionId);

        var session = new BotSessionState(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            chatSession.Id,
            definition.Id,
            flow.Id,
            flow.Version,
            binding.ChannelType);
        session.BindOwner(visitorId, CurrentUser.Id);
        var run = QuestionRun.Start(script, Clock.Now);
        if (run.Status == BotSessionStatus.AwaitingUserInput && run.CurrentStepKey != null)
        {
            session.EnterAwaiting(GuidGenerator.Create(), run.CurrentStepKey, Clock.Now);
        }

        await SessionRepository.InsertAsync(session, autoSave: true);
        await PostWelcomeAsync(chatSession.Id, definition.WelcomeMessage, chatSession.AccessMode);
        Guid? cardMessageId = null;
        var current = run.Current(script);
        if (current != null)
        {
            cardMessageId = await PostCardAsync(chatSession.Id, current, chatSession.AccessMode);
        }
        else
        {
            await FinishAsync(session, definition, script, chatSession.AccessMode);
        }

        return await BuildTurnAsync(session, definition, binding.Presentation, visitorId, script, cardMessageId);
    }

    [AllowAnonymous]
    public virtual async Task<PublicBotTurnDto> MessageAsync(PublicBotMessageInput input)
    {
        await CheckEnabledAsync();
        var session = await SessionRepository.GetAsync(input.BotSessionId);
        session.EnsureCaller(CurrentUser.Id, input.AnonymousVisitorId);
        session.EnsureAwaitingStep(input.StepKey);
        var definition = await RequireDefinitionAsync(session.BotDefinitionId);
        var binding = await CurrentBindingAsync(definition.Id, session.ChannelType);
        var flow = await FlowRepository.GetAsync(session.FlowId);
        var link = await ChatBridge.FindChatBotLinkAsync(session.ChatSessionId);
        var mode = ParseMode(link?.QuestionMode) ?? QuestionRunMode.ScriptedFlow;
        var script = QuestionScriptMapper.FromFlow(flow, mode);
        if (mode == QuestionRunMode.FormDriven && link?.FormDefinitionId != null)
        {
            var form = await ReadFormAsync(link.FormDefinitionId.Value);
            script = QuestionScriptMapper.OverlaySkipRules(script, form);
        }

        var run = Restore(session);
        var handOff = definition.HandoffMode == BotHandoffMode.OperatorInbox;
        run.Answer(
            script,
            input.StepKey,
            input.SelectedOptionValue,
            input.AnswerText,
            input.IsCustomAnswer,
            Clock.Now,
            handOff);
        var stored = run.Answers.Last();
        var next = run.CurrentStepKey;
        var branched = !string.Equals(next ?? string.Empty, script.Find(input.StepKey)?.DefaultNextStepKey ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        if (input.QuestionMessageId.HasValue &&
            (!string.IsNullOrWhiteSpace(stored.SelectedOptionValue) || !string.IsNullOrWhiteSpace(stored.AnswerText)))
        {
            await ChatBridge.RecordQuestionAnswerAsync(new RecordQuestionAnswerInput
            {
                MessageId = input.QuestionMessageId.Value,
                SelectedReplyValue = stored.SelectedOptionValue,
                CustomText = stored.IsCustomAnswer || string.IsNullOrWhiteSpace(stored.SelectedOptionValue)
                    ? stored.AnswerText
                    : null,
                AnonymousVisitorId = session.AnonymousVisitorId
            });
        }

        session.RecordAnswer(
            GuidGenerator.Create(),
            input.StepKey,
            stored.AnswerText,
            stored.SelectedOptionValue,
            stored.IsCustomAnswer,
            input.QuestionMessageId,
            next,
            string.IsNullOrWhiteSpace(next) ? null : GuidGenerator.Create(),
            branched,
            Clock.Now,
            handOff);
        Guid? cardMessageId = null;
        var accessMode = ParseAccess(definition.DefaultAccessMode);
        var current = run.Current(script);
        if (current != null)
        {
            cardMessageId = await PostCardAsync(session.ChatSessionId, current, accessMode);
        }
        else
        {
            await FinishAsync(session, definition, script, accessMode);
            if (definition.HandoffMode == BotHandoffMode.Close)
            {
                session.Close();
                await ChatBridge.CloseSessionAsync(session.ChatSessionId);
            }
        }

        await SessionRepository.UpdateAsync(session, autoSave: true);
        return await BuildTurnAsync(session, definition, binding?.Presentation ?? BotPresentation.Chat, session.AnonymousVisitorId, script, cardMessageId);
    }

    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual async Task<PublicBotTurnDto> StartAgentAsync(StartAgentQuestionsInput input)
    {
        await CheckEnabledAsync();
        var definition = await RequireDefinitionAsync(input.BotDefinitionId);
        if (input.Questions.Count == 0)
        {
            throw new BusinessException(ChatBotErrorCodes.IntakeFlowInvalid)
                .WithData("reason", "StepsRequired");
        }

        var script = QuestionScriptMapper.FromDto(new QuestionScriptDto
        {
            Mode = QuestionRunMode.AgentDriven,
            Steps = input.Questions.Select(question => new QuestionStepDto
            {
                Key = question.Key,
                Prompt = question.Prompt,
                StepType = question.StepType,
                AllowCustomAnswer = question.AllowCustomAnswer,
                Required = question.Required,
                DefaultNextStepKey = question.DefaultNextStepKey,
                Options = question.Options.Select(option => new QuestionOptionDto
                {
                    Value = option.Value,
                    Label = option.Label,
                    NextStepKey = option.NextStepKey
                }).ToList(),
                Rules = question.Rules.Select(rule => new QuestionRuleDto
                {
                    Id = GuidGenerator.Create(),
                    SortOrder = rule.SortOrder,
                    ConditionKind = rule.ConditionKind,
                    ConditionFieldKey = rule.ConditionFieldKey,
                    ConditionValue = rule.ConditionValue,
                    Action = rule.Action,
                    TargetKey = rule.TargetKey
                }).ToList()
            }).ToList()
        });
        var flow = await MaterializeAsync(definition, script);
        var visitorId = string.IsNullOrWhiteSpace(input.AnonymousVisitorId)
            ? GuidGenerator.Create().ToString("N")
            : input.AnonymousVisitorId.Trim();
        var chatSession = await Chat.CreateSessionAsync(new CreateChatSessionInput
        {
            Title = definition.Name,
            AccessMode = AccessMode.Internal,
            ConversationKind = ConversationKind.Assistant,
            ChannelOrigin = ChannelOrigin.Api,
            ExternalOrchestration = true,
            AnonymousVisitorId = visitorId,
            Participants = new List<AddChatParticipantInput>
            {
                new()
                {
                    AnonymousVisitorId = visitorId,
                    ParticipantKind = ChatMessageSenderKind.Visitor,
                    DisplayName = definition.Name
                }
            }
        });
        await ChatBridge.LinkChatBotAsync(chatSession.Id, definition.Id, QuestionRunMode.AgentDriven.ToString(), null);
        var session = new BotSessionState(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            chatSession.Id,
            definition.Id,
            flow.Id,
            flow.Version,
            BotChannelType.Api);
        session.BindOwner(visitorId, CurrentUser.Id);
        var run = QuestionRun.Start(script, Clock.Now);
        if (run.CurrentStepKey != null)
        {
            session.EnterAwaiting(GuidGenerator.Create(), run.CurrentStepKey, Clock.Now);
        }

        await SessionRepository.InsertAsync(session, autoSave: true);
        Guid? cardMessageId = null;
        var current = run.Current(script);
        if (current != null)
        {
            cardMessageId = await PostCardAsync(chatSession.Id, current, chatSession.AccessMode);
        }

        return await BuildTurnAsync(session, definition, BotPresentation.Chat, visitorId, script, cardMessageId);
    }

    protected virtual async Task<BotChannelBinding> RequireBindingAsync(string bindingKey)
    {
        var binding = await ChannelResolver.FindEnabledBindingAsync(bindingKey);
        if (binding == null)
        {
            throw new BusinessException(ChatBotErrorCodes.BotNotFound);
        }

        if (!binding.IsEnabled)
        {
            throw new BusinessException(ChatBotErrorCodes.BindingDisabled);
        }

        return binding;
    }

    protected virtual async Task<BotDefinition> RequireDefinitionAsync(Guid id)
    {
        var definition = await DefinitionRepository.GetAsync(id);
        if (!definition.IsEnabled)
        {
            throw new BusinessException(ChatBotErrorCodes.BotDisabled);
        }

        return definition;
    }

    protected virtual async Task<QuestionScript> BuildScriptAsync(
        BotDefinition definition,
        QuestionRunMode mode,
        Guid? formDefinitionId,
        IReadOnlyList<AgentQuestionInput>? agentQuestions)
    {
        if (mode == QuestionRunMode.FormDriven)
        {
            if (formDefinitionId == null)
            {
                throw new BusinessException(ChatBotErrorCodes.IntakeFlowInvalid)
                    .WithData("reason", "FormRequired");
            }

            var script = await ReadFormAsync(formDefinitionId.Value)
                ?? throw new BusinessException(ChatBotErrorCodes.FormCatalogUnavailable);
            if (script.Steps.Count == 0)
            {
                throw new BusinessException(ChatBotErrorCodes.FormCatalogUnavailable);
            }

            return script;
        }

        var published = await FlowRepository.FindPublishedByBotAsync(definition.Id)
            ?? throw new BusinessException(ChatBotErrorCodes.NoPublishedFlow);
        return QuestionScriptMapper.FromFlow(published, QuestionRunMode.ScriptedFlow);
    }

    protected virtual async Task<QuestionScript?> ReadFormAsync(Guid formDefinitionId)
    {
        foreach (var reader in FormReaders)
        {
            var dto = await reader.FindPublishedAsync(formDefinitionId);
            if (dto != null)
            {
                return QuestionScriptMapper.FromDto(dto);
            }
        }

        return null;
    }

    protected virtual async Task<BotIntakeFlow> MaterializeAsync(BotDefinition definition, QuestionScript script)
    {
        if (script.Mode == QuestionRunMode.ScriptedFlow)
        {
            return await FlowRepository.FindPublishedByBotAsync(definition.Id)
                ?? throw new BusinessException(ChatBotErrorCodes.NoPublishedFlow);
        }

        var flow = new BotIntakeFlow(GuidGenerator.Create(), CurrentTenant.Id, definition.Id, 0);
        var steps = script.Steps.ToList();
        for (var index = 0; index < steps.Count; index++)
        {
            var source = steps[index];
            var step = new BotIntakeStep(
                GuidGenerator.Create(),
                source.Key,
                source.StepType,
                BotPresentation.Both,
                source.Prompt,
                index,
                source.AllowCustomAnswer,
                source.DefaultNextStepKey ?? (index + 1 < steps.Count ? steps[index + 1].Key : null));
            var optionOrder = 0;
            foreach (var option in source.Options)
            {
                step.AddOption(new BotIntakeStepOption(GuidGenerator.Create(), optionOrder++, option.Value, option.Label, option.NextStepKey));
            }

            var ruleOrder = 0;
            foreach (var rule in source.Rules.Where(rule => rule.Action == QuestionRuleAction.Next))
            {
                step.AddBranchRule(new BotIntakeBranchRule(
                    GuidGenerator.Create(),
                    ruleOrder++,
                    rule.ConditionKind,
                    rule.TargetKey,
                    rule.ConditionFieldKey,
                    rule.ConditionValue));
            }

            flow.AddStep(step);
        }

        flow.ValidateGraph();
        await FlowRepository.InsertAsync(flow, autoSave: true);
        return flow;
    }

    protected virtual async Task PostWelcomeAsync(Guid chatSessionId, string? welcome, AccessMode accessMode)
    {
        if (string.IsNullOrWhiteSpace(welcome))
        {
            return;
        }

        await ChatBridge.PostQuestionCardAsync(new PostQuestionCardInput
        {
            SessionId = chatSessionId,
            Question = welcome.Trim(),
            AllowCustomAnswer = false,
            AccessMode = accessMode
        });
    }

    protected virtual Task<Guid> PostCardAsync(Guid chatSessionId, QuestionStep step, AccessMode accessMode)
    {
        return ChatBridge.PostQuestionCardAsync(new PostQuestionCardInput
        {
            SessionId = chatSessionId,
            Question = step.Prompt,
            AllowCustomAnswer = step.AllowCustomAnswer,
            AccessMode = accessMode,
            Replies = step.Options.Select(option => new QuestionCardReplyInput
            {
                Value = option.Value,
                Label = option.Label
            }).ToList()
        });
    }

    public virtual async Task<BotChannelUpdateResult> AcceptAsync(BotChannelUpdateInput input)
    {
        await CheckEnabledAsync();
        BotChannelBinding? binding;
        using (DataFilter.Disable<Volo.Abp.MultiTenancy.IMultiTenant>())
        {
            binding = await LazyServiceProvider.LazyGetRequiredService<IBotChannelBindingRepository>()
                .FindAsync(input.BindingId);
        }

        if (binding == null)
        {
            return new BotChannelUpdateResult();
        }

        if (input.TenantId.HasValue && binding.TenantId != input.TenantId)
        {
            return new BotChannelUpdateResult { Found = true };
        }

        using (CurrentTenant.Change(binding.TenantId))
        {
            var secrets = BotChannelSecrets.Decrypt(
                LazyServiceProvider.LazyGetRequiredService<Volo.Abp.Security.Encryption.IStringEncryptionService>(),
                binding.EncryptedSecretsBlob);
            if (!BotChannelSecrets.FixedEquals(secrets.WebhookSecret, input.WebhookSecret))
            {
                return new BotChannelUpdateResult { Found = true };
            }

            binding.EnsureEnabled();
            var definition = await RequireDefinitionAsync(binding.BotDefinitionId);
            if (string.IsNullOrWhiteSpace(input.ChatId))
            {
                return new BotChannelUpdateResult { Found = true, Authorized = true };
            }

            var thread = BotTelegramThread.Create(binding.Id, input.ChatId);
            var visitorId = string.IsNullOrWhiteSpace(input.TelegramUserId)
                ? input.ChatId.Trim()
                : input.TelegramUserId.Trim();
            var existingChatId = await ChatBridge.FindSessionIdByExternalThreadAsync(BotConnectorNames.Telegram, thread);
            BotSessionState? session = existingChatId.HasValue
                ? await SessionRepository.FindByChatSessionIdAsync(existingChatId.Value)
                : null;
            if (session == null)
            {
                var started = await StartChannelSessionAsync(binding, definition, visitorId, thread);
                return new BotChannelUpdateResult
                {
                    Found = true,
                    Authorized = true,
                    BotSessionId = started.BotSessionId,
                    ChatSessionId = started.ChatSessionId,
                    ExternalThreadId = thread,
                    Replies = ToChannelReplies(started, includeWelcome: true)
                };
            }

            var answer = !string.IsNullOrWhiteSpace(input.CallbackData) ? input.CallbackData : input.Text;
            if (session.Status == BotSessionStatus.AwaitingUserInput && !string.IsNullOrWhiteSpace(answer))
            {
                var turn = await MessageAsync(new PublicBotMessageInput
                {
                    BotSessionId = session.Id,
                    StepKey = session.CurrentStepKey ?? string.Empty,
                    SelectedOptionValue = input.CallbackData,
                    AnswerText = string.IsNullOrWhiteSpace(input.CallbackData) ? input.Text : null,
                    AnonymousVisitorId = session.AnonymousVisitorId
                });
                return new BotChannelUpdateResult
                {
                    Found = true,
                    Authorized = true,
                    BotSessionId = turn.BotSessionId,
                    ChatSessionId = turn.ChatSessionId,
                    ExternalThreadId = thread,
                    Replies = ToChannelReplies(turn, includeWelcome: false)
                };
            }

            var replies = new List<BotChannelReplyDto>();
            if (definition.AiEnabled && !string.IsNullOrWhiteSpace(input.Text) &&
                session.Status is BotSessionStatus.Completed or BotSessionStatus.AiActive or BotSessionStatus.HandedOff)
            {
                var reply = await AiReplies.TryReplyAsync(session.Id, input.Text);
                if (reply != null && !string.IsNullOrWhiteSpace(reply.Text))
                {
                    if (reply.FromModel && session.Status == BotSessionStatus.Completed)
                    {
                        session.MarkAiActive();
                        await SessionRepository.UpdateAsync(session, autoSave: true);
                    }

                    await ChatBridge.PostAssistantTextAsync(session.ChatSessionId, reply.Text);
                    replies.Add(new BotChannelReplyDto { Text = reply.Text });
                }
            }

            return new BotChannelUpdateResult
            {
                Found = true,
                Authorized = true,
                BotSessionId = session.Id,
                ChatSessionId = session.ChatSessionId,
                ExternalThreadId = thread,
                Replies = replies
            };
        }
    }

    protected virtual async Task FinishAsync(
        BotSessionState session,
        BotDefinition definition,
        QuestionScript script,
        AccessMode accessMode)
    {
        if (!string.IsNullOrWhiteSpace(definition.CompletionMessage))
        {
            await PostWelcomeAsync(session.ChatSessionId, definition.CompletionMessage, accessMode);
        }

        if (definition.AiEnabled)
        {
            var reply = await AiReplies.TryReplyAsync(session.Id, script.Steps.LastOrDefault()?.Prompt ?? definition.Name);
            if (reply != null && !string.IsNullOrWhiteSpace(reply.Text))
            {
                if (reply.FromModel && session.Status == BotSessionStatus.Completed)
                {
                    session.MarkAiActive();
                }

                _assistantReply = reply.Text;
                await ChatBridge.PostAssistantTextAsync(session.ChatSessionId, reply.Text);
            }
        }

        var publisher = LazyServiceProvider.LazyGetService<BotLifecyclePublisher>();
        if (publisher != null)
        {
            await publisher.PublishIntakeCompletedAsync(session);
            if (session.Status == BotSessionStatus.HandedOff)
            {
                await publisher.PublishHandoffAsync(session);
            }
        }
    }

    protected virtual async Task<PublicBotTurnDto> BuildTurnAsync(
        BotSessionState session,
        BotDefinition definition,
        BotPresentation presentation,
        string? anonymousVisitorId,
        QuestionScript? script = null,
        Guid? openCardMessageId = null)
    {
        script ??= QuestionScriptMapper.FromFlow(await FlowRepository.GetAsync(session.FlowId), QuestionRunMode.ScriptedFlow);
        var current = script.Find(session.CurrentStepKey);
        var index = 0;
        if (current != null)
        {
            index = script.Steps.ToList().FindIndex(step => string.Equals(step.Key, current.Key, StringComparison.OrdinalIgnoreCase));
        }

        var transcript = new List<PublicBotTranscriptItemDto>();
        if (!string.IsNullOrWhiteSpace(definition.WelcomeMessage))
        {
            transcript.Add(new PublicBotTranscriptItemDto { Body = definition.WelcomeMessage });
        }

        foreach (var answer in session.Answers.OrderBy(item => item.Sequence))
        {
            var step = script.Find(answer.StepKey);
            if (step != null)
            {
                transcript.Add(new PublicBotTranscriptItemDto
                {
                    MessageId = answer.QuestionMessageId,
                    Card = ToCard(step, answer.QuestionMessageId, true, answer.SelectedOptionValue, answer.AnswerText)
                });
            }

            transcript.Add(new PublicBotTranscriptItemDto
            {
                FromVisitor = true,
                Body = string.IsNullOrWhiteSpace(answer.AnswerText) ? answer.SelectedOptionValue ?? string.Empty : answer.AnswerText
            });
        }

        PublicBotQuestionCardDto? card = null;
        if (current != null && session.Status == BotSessionStatus.AwaitingUserInput)
        {
            card = ToCard(current, openCardMessageId, false, null, null);
            transcript.Add(new PublicBotTranscriptItemDto
            {
                MessageId = openCardMessageId,
                Card = card,
                Body = current.Prompt
            });
        }
        else if (session.Status is BotSessionStatus.Completed or BotSessionStatus.HandedOff or BotSessionStatus.Closed &&
                 !string.IsNullOrWhiteSpace(definition.CompletionMessage))
        {
            transcript.Add(new PublicBotTranscriptItemDto { Body = definition.CompletionMessage });
        }

        return new PublicBotTurnDto
        {
            BotSessionId = session.Id,
            ChatSessionId = session.ChatSessionId,
            AnonymousVisitorId = anonymousVisitorId ?? string.Empty,
            Status = session.Status,
            CurrentStepKey = session.CurrentStepKey,
            WelcomeMessage = definition.WelcomeMessage,
            CompletionMessage = definition.CompletionMessage,
            AssistantReply = _assistantReply,
            Presentation = presentation,
            StepNumber = index < 0 ? 0 : index + 1,
            StepCount = script.Steps.Count,
            Card = card,
            Transcript = transcript
        };
    }

    protected virtual async Task<PublicBotTurnDto> StartChannelSessionAsync(
        BotChannelBinding binding,
        BotDefinition definition,
        string visitorId,
        string externalThreadId)
    {
        var script = await BuildScriptAsync(definition, QuestionRunMode.ScriptedFlow, null, null);
        var flow = await MaterializeAsync(definition, script);
        var chatSession = await Chat.CreateSessionAsync(new CreateChatSessionInput
        {
            Title = definition.Name,
            AccessMode = ParseAccess(definition.DefaultAccessMode),
            ConversationKind = ParseKind(definition.DefaultConversationKind),
            ChannelOrigin = ChannelOrigin.Telegram,
            ExternalOrchestration = true,
            AnonymousVisitorId = visitorId,
            Participants = new List<AddChatParticipantInput>
            {
                new()
                {
                    AnonymousVisitorId = visitorId,
                    ParticipantKind = ChatMessageSenderKind.Visitor,
                    DisplayName = definition.Name
                }
            }
        });
        await ChatBridge.LinkChatBotAsync(chatSession.Id, definition.Id, QuestionRunMode.ScriptedFlow.ToString(), null);
        await ChatBridge.SetConnectorThreadAsync(chatSession.Id, BotConnectorNames.Telegram, externalThreadId);
        var session = new BotSessionState(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            chatSession.Id,
            definition.Id,
            flow.Id,
            flow.Version,
            BotChannelType.Telegram);
        session.BindOwner(visitorId, CurrentUser.Id);
        var run = QuestionRun.Start(script, Clock.Now);
        if (run.Status == BotSessionStatus.AwaitingUserInput && run.CurrentStepKey != null)
        {
            session.EnterAwaiting(GuidGenerator.Create(), run.CurrentStepKey, Clock.Now);
        }

        await SessionRepository.InsertAsync(session, autoSave: true);
        await PostWelcomeAsync(chatSession.Id, definition.WelcomeMessage, chatSession.AccessMode);
        Guid? cardMessageId = null;
        var current = run.Current(script);
        if (current != null)
        {
            cardMessageId = await PostCardAsync(chatSession.Id, current, chatSession.AccessMode);
        }
        else
        {
            await FinishAsync(session, definition, script, chatSession.AccessMode);
        }

        return await BuildTurnAsync(session, definition, binding.Presentation, visitorId, script, cardMessageId);
    }

    protected virtual List<BotChannelReplyDto> ToChannelReplies(PublicBotTurnDto turn, bool includeWelcome)
    {
        var replies = new List<BotChannelReplyDto>();
        if (includeWelcome && !string.IsNullOrWhiteSpace(turn.WelcomeMessage))
        {
            replies.Add(new BotChannelReplyDto { Text = turn.WelcomeMessage });
        }

        if (turn.Card != null)
        {
            replies.Add(new BotChannelReplyDto
            {
                Text = turn.Card.Prompt,
                Buttons = turn.Card.Replies.Select(reply => new BotChannelButtonDto
                {
                    Label = reply.Label,
                    Value = reply.Value
                }).ToList()
            });
        }
        else if (!string.IsNullOrWhiteSpace(turn.CompletionMessage))
        {
            replies.Add(new BotChannelReplyDto { Text = turn.CompletionMessage });
        }

        if (!string.IsNullOrWhiteSpace(turn.AssistantReply))
        {
            replies.Add(new BotChannelReplyDto { Text = turn.AssistantReply });
        }

        return replies;
    }

    protected virtual async Task<BotChannelBinding?> CurrentBindingAsync(Guid botDefinitionId, BotChannelType channelType)
    {
        var bindings = await LazyServiceProvider.LazyGetRequiredService<IBotChannelBindingRepository>()
            .GetListAsync();
        return bindings.FirstOrDefault(binding => binding.BotDefinitionId == botDefinitionId && binding.ChannelType == channelType && binding.IsEnabled)
            ?? bindings.FirstOrDefault(binding => binding.BotDefinitionId == botDefinitionId && binding.IsEnabled);
    }

    protected virtual QuestionRun Restore(BotSessionState session)
    {
        return QuestionRun.Restore(
            session.Status,
            session.CurrentStepKey,
            session.Answers.OrderBy(answer => answer.Sequence).Select(answer => new QuestionStoredAnswer
            {
                StepKey = answer.StepKey,
                AnswerText = answer.AnswerText,
                SelectedOptionValue = answer.SelectedOptionValue,
                IsCustomAnswer = answer.IsCustomAnswer
            }),
            session.Path.OrderBy(step => step.Sequence).Select(step => new QuestionPathEntry
            {
                StepKey = step.StepKey,
                Outcome = step.Outcome,
                EnteredAt = step.EnteredAt,
                LeftAt = step.LeftAt
            }));
    }

    protected virtual PublicBotQuestionCardDto ToCard(
        QuestionStep step,
        Guid? messageId,
        bool answered,
        string? selected,
        string? text)
    {
        return new PublicBotQuestionCardDto
        {
            MessageId = messageId,
            StepKey = step.Key,
            Prompt = step.Prompt,
            StepType = step.StepType,
            AllowCustomAnswer = step.AllowCustomAnswer,
            IsAnswered = answered,
            SelectedReplyValue = selected,
            AnswerText = text,
            Replies = step.Options.Select(option => new PublicBotReplyDto
            {
                Value = option.Value,
                Label = option.Label
            }).ToList()
        };
    }

    protected virtual AccessMode ParseAccess(string? value)
    {
        return Enum.TryParse<AccessMode>(value, true, out var parsed) ? parsed : AccessMode.PublicAnonymous;
    }

    protected virtual ConversationKind ParseKind(string? value)
    {
        return Enum.TryParse<ConversationKind>(value, true, out var parsed) ? parsed : ConversationKind.Support;
    }

    protected virtual QuestionRunMode? ParseMode(string? value)
    {
        return Enum.TryParse<QuestionRunMode>(value, true, out var parsed) ? parsed : null;
    }
}
