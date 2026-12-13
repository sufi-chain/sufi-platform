using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;

public class BotSessionAppService : ChatBotAppService, IBotSessionAppService
{
    protected IBotSessionStateRepository Repository { get; }
    protected IBotDefinitionRepository DefinitionRepository { get; }
    protected IBotIntakeFlowRepository FlowRepository { get; }

    public BotSessionAppService(
        IBotSessionStateRepository repository,
        IBotDefinitionRepository definitionRepository,
        IBotIntakeFlowRepository flowRepository)
    {
        Repository = repository;
        DefinitionRepository = definitionRepository;
        FlowRepository = flowRepository;
    }

    [Authorize(ChatBotPermissions.Sessions.View)]
    public virtual async Task<BotSessionStateDto> GetAsync(Guid id)
    {
        await CheckEnabledAsync();
        return ChatBotApplicationMappers.ToDto(await Repository.GetAsync(id));
    }

    [Authorize(ChatBotPermissions.Sessions.View)]
    public virtual async Task<BotSessionStateDto?> FindByChatSessionAsync(Guid chatSessionId)
    {
        await CheckEnabledAsync();
        var session = await Repository.FindByChatSessionIdAsync(chatSessionId);
        return session == null ? null : ChatBotApplicationMappers.ToDto(session);
    }

    [Authorize(ChatBotPermissions.Sessions.View)]
    public virtual async Task<ListResultDto<BotSessionStateDto>> GetListByBotAsync(Guid botDefinitionId)
    {
        await CheckEnabledAsync();
        var items = await Repository.GetListByBotAsync(botDefinitionId);
        return new ListResultDto<BotSessionStateDto>(items.Select(ChatBotApplicationMappers.ToDto).ToList());
    }

    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual async Task<BotSessionStateDto> StartAsync(StartBotSessionInput input)
    {
        await CheckEnabledAsync();
        var existing = await Repository.FindByChatSessionIdAsync(input.ChatSessionId);
        if (existing != null)
        {
            return ChatBotApplicationMappers.ToDto(existing);
        }

        var definition = await DefinitionRepository.GetAsync(input.BotDefinitionId);
        if (!definition.IsEnabled)
        {
            throw new BusinessException(ChatBotErrorCodes.BotDisabled);
        }

        var flow = await FlowRepository.FindPublishedByBotAsync(definition.Id)
            ?? throw new BusinessException(ChatBotErrorCodes.NoPublishedFlow);
        var entryKey = input.EntryStepKey.IsNullOrWhiteSpace()
            ? flow.Steps.OrderBy(step => step.SortOrder).ThenBy(step => step.Key).First().Key
            : input.EntryStepKey.Trim();
        if (flow.FindStep(entryKey) == null)
        {
            throw new BusinessException(ChatBotErrorCodes.IntakeFlowInvalid)
                .WithData("reason", "UnknownNextStep")
                .WithData("stepKey", entryKey);
        }

        var session = new BotSessionState(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.ChatSessionId,
            definition.Id,
            flow.Id,
            flow.Version,
            input.ChannelType);
        session.EnterAwaiting(GuidGenerator.Create(), entryKey, Clock.Now);
        await Repository.InsertAsync(session, autoSave: true);
        return ChatBotApplicationMappers.ToDto(session);
    }

    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual async Task<BotSessionStateDto> RecordAnswerAsync(Guid id, RecordBotStepAnswerInput input)
    {
        await CheckEnabledAsync();
        var session = await Repository.GetAsync(id);
        var flow = await FlowRepository.GetAsync(session.FlowId);
        BotAnswerChecker.EnsureAcceptable(
            session,
            flow,
            input.StepKey,
            input.SelectedOptionValue,
            input.AnswerText,
            input.IsCustomAnswer);
        var step = flow.FindStep(input.StepKey)
            ?? throw new BusinessException(ChatBotErrorCodes.UnexpectedStep);
        var current = new BotAnswerSnapshot(input.StepKey, input.SelectedOptionValue, input.AnswerText, input.IsCustomAnswer);
        var earlier = session.Answers.Select(answer =>
            new BotAnswerSnapshot(answer.StepKey, answer.SelectedOptionValue, answer.AnswerText, answer.IsCustomAnswer));
        var next = BotFlowNavigator.ResolveNextStepKey(step, current, earlier);
        var branched = !string.Equals(next ?? string.Empty, step.DefaultNextStepKey ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        session.RecordAnswer(
            GuidGenerator.Create(),
            input.StepKey,
            input.AnswerText,
            input.SelectedOptionValue,
            input.IsCustomAnswer,
            input.QuestionMessageId,
            next,
            next.IsNullOrWhiteSpace() ? null : GuidGenerator.Create(),
            branched,
            Clock.Now);
        await Repository.UpdateAsync(session, autoSave: true);
        return ChatBotApplicationMappers.ToDto(session);
    }

    [Authorize(ChatBotPermissions.Sessions.Handoff)]
    public virtual async Task<BotSessionStateDto> HandOffAsync(Guid id)
    {
        await CheckEnabledAsync();
        var session = await Repository.GetAsync(id);
        session.HandOff();
        await Repository.UpdateAsync(session, autoSave: true);
        var publisher = LazyServiceProvider.LazyGetService<BotLifecyclePublisher>();
        if (publisher != null)
        {
            await publisher.PublishHandoffAsync(session);
        }

        return ChatBotApplicationMappers.ToDto(session);
    }

    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual async Task<BotSessionStateDto> CloseAsync(Guid id)
    {
        await CheckEnabledAsync();
        var session = await Repository.GetAsync(id);
        session.Close();
        await Repository.UpdateAsync(session, autoSave: true);
        return ChatBotApplicationMappers.ToDto(session);
    }
}
