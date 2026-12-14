using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Permissions;
using Volo.Abp.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;

public class BotIntakeFlowAppService : ChatBotAppService, IBotIntakeFlowAppService
{
    protected IBotIntakeFlowRepository Repository { get; }
    protected IBotDefinitionRepository DefinitionRepository { get; }

    public BotIntakeFlowAppService(
        IBotIntakeFlowRepository repository,
        IBotDefinitionRepository definitionRepository)
    {
        Repository = repository;
        DefinitionRepository = definitionRepository;
    }

    [Authorize(ChatBotPermissions.Bots.Default)]
    public virtual async Task<BotIntakeFlowDto> GetAsync(Guid id)
    {
        await CheckEnabledAsync();
        return ChatBotApplicationMappers.ToDto(await Repository.GetAsync(id));
    }

    [Authorize(ChatBotPermissions.Bots.Default)]
    public virtual async Task<ListResultDto<BotIntakeFlowDto>> GetListByBotAsync(Guid botDefinitionId)
    {
        await CheckEnabledAsync();
        var flows = await Repository.GetListByBotAsync(botDefinitionId);
        return new ListResultDto<BotIntakeFlowDto>(flows.Select(ChatBotApplicationMappers.ToDto).ToList());
    }

    [Authorize(ChatBotPermissions.Bots.Default)]
    public virtual async Task<BotIntakeFlowDto?> FindPublishedAsync(Guid botDefinitionId)
    {
        await CheckEnabledAsync();
        var flow = await Repository.FindPublishedByBotAsync(botDefinitionId);
        return flow == null ? null : ChatBotApplicationMappers.ToDto(flow);
    }

    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual async Task<BotIntakeFlowDto> CreateAsync(CreateBotIntakeFlowInput input)
    {
        await CheckEnabledAsync();
        await DefinitionRepository.GetAsync(input.BotDefinitionId);
        var version = await Repository.GetMaxVersionAsync(input.BotDefinitionId) + 1;
        var flow = new BotIntakeFlow(GuidGenerator.Create(), CurrentTenant.Id, input.BotDefinitionId, version);
        foreach (var step in BuildSteps(input.Steps))
        {
            flow.AddStep(step);
        }

        flow.ValidateGraph();
        await Repository.InsertAsync(flow, autoSave: true);
        return ChatBotApplicationMappers.ToDto(flow);
    }

    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual async Task<BotIntakeFlowDto> SaveStepsAsync(Guid id, SaveBotIntakeFlowStepsInput input)
    {
        await CheckEnabledAsync();
        var flow = await Repository.GetAsync(id);
        flow.ReplaceSteps(BuildSteps(input.Steps));
        flow.ValidateGraph();
        await Repository.UpdateAsync(flow, autoSave: true);
        return ChatBotApplicationMappers.ToDto(flow);
    }

    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual async Task<BotIntakeFlowDto> PublishAsync(Guid id)
    {
        await CheckEnabledAsync();
        var flow = await Repository.GetAsync(id);
        flow.Publish(Clock.Now);
        var others = await Repository.GetListByBotAsync(flow.BotDefinitionId);
        foreach (var other in others.Where(item => item.Id != flow.Id && item.IsPublished))
        {
            other.Unpublish();
            await Repository.UpdateAsync(other);
        }

        var definition = await DefinitionRepository.GetAsync(flow.BotDefinitionId);
        definition.AssignIntakeFlow(flow.Id);
        await DefinitionRepository.UpdateAsync(definition);
        await Repository.UpdateAsync(flow, autoSave: true);
        return ChatBotApplicationMappers.ToDto(flow);
    }

    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual async Task<BotIntakeFlowDto> UnpublishAsync(Guid id)
    {
        await CheckEnabledAsync();
        var flow = await Repository.GetAsync(id);
        flow.Unpublish();
        var definition = await DefinitionRepository.GetAsync(flow.BotDefinitionId);
        if (definition.IntakeFlowId == flow.Id)
        {
            definition.ClearIntakeFlow();
            await DefinitionRepository.UpdateAsync(definition);
        }

        await Repository.UpdateAsync(flow, autoSave: true);
        return ChatBotApplicationMappers.ToDto(flow);
    }

    protected virtual List<BotIntakeStep> BuildSteps(IEnumerable<BotIntakeStepInput> inputs)
    {
        var steps = new List<BotIntakeStep>();
        foreach (var input in inputs)
        {
            var step = new BotIntakeStep(
                GuidGenerator.Create(),
                input.Key,
                input.StepType,
                input.Presentation,
                input.Prompt,
                input.SortOrder,
                input.AllowCustomAnswer,
                input.DefaultNextStepKey);
            foreach (var option in input.Options)
            {
                step.AddOption(new BotIntakeStepOption(
                    GuidGenerator.Create(),
                    option.SortOrder,
                    option.Value,
                    option.Label,
                    option.NextStepKey));
            }

            foreach (var rule in input.BranchRules)
            {
                step.AddBranchRule(new BotIntakeBranchRule(
                    GuidGenerator.Create(),
                    rule.SortOrder,
                    rule.ConditionKind,
                    rule.NextStepKey,
                    rule.ConditionFieldKey,
                    rule.ConditionValue));
            }

            steps.Add(step);
        }

        return steps;
    }
}
