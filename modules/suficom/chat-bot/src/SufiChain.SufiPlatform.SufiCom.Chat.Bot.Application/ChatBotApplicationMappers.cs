using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using Volo.Abp;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public static class ChatBotApplicationMappers
{
    public static BotDefinitionDto ToDto(BotDefinition entity)
    {
        return new BotDefinitionDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Slug = entity.Slug,
            IsEnabled = entity.IsEnabled,
            WelcomeMessage = entity.WelcomeMessage,
            CompletionMessage = entity.CompletionMessage,
            DefaultConversationKind = entity.DefaultConversationKind,
            DefaultAccessMode = entity.DefaultAccessMode,
            PromptTemplateName = entity.PromptTemplateName,
            PromptVariablesJson = entity.PromptVariablesJson,
            AiWorkspaceName = entity.AiWorkspaceName,
            AiEnabled = entity.AiEnabled,
            HandoffMode = entity.HandoffMode,
            IntakeFlowId = entity.IntakeFlowId,
            CreationTime = entity.CreationTime,
            CreatorId = entity.CreatorId,
            LastModificationTime = entity.LastModificationTime,
            LastModifierId = entity.LastModifierId,
            DeletionTime = entity.DeletionTime,
            DeleterId = entity.DeleterId,
            IsDeleted = entity.IsDeleted
        };
    }

    public static BotIntakeFlowDto ToDto(BotIntakeFlow entity)
    {
        return new BotIntakeFlowDto
        {
            Id = entity.Id,
            BotDefinitionId = entity.BotDefinitionId,
            Version = entity.Version,
            IsPublished = entity.IsPublished,
            PublishedAt = entity.PublishedAt,
            Steps = entity.Steps
                .OrderBy(step => step.SortOrder)
                .ThenBy(step => step.Key)
                .Select(ToDto)
                .ToList()
        };
    }

    public static BotIntakeStepDto ToDto(BotIntakeStep step)
    {
        return new BotIntakeStepDto
        {
            Id = step.Id,
            Key = step.Key,
            StepType = step.StepType,
            Presentation = step.Presentation,
            Prompt = step.Prompt,
            SortOrder = step.SortOrder,
            AllowCustomAnswer = step.AllowCustomAnswer,
            DefaultNextStepKey = step.DefaultNextStepKey,
            Options = step.Options.OrderBy(option => option.SortOrder).Select(option => new BotIntakeStepOptionDto
            {
                Id = option.Id,
                SortOrder = option.SortOrder,
                Value = option.Value,
                Label = option.Label,
                NextStepKey = option.NextStepKey
            }).ToList(),
            BranchRules = step.BranchRules.OrderBy(rule => rule.SortOrder).Select(rule => new BotIntakeBranchRuleDto
            {
                Id = rule.Id,
                SortOrder = rule.SortOrder,
                ConditionKind = rule.ConditionKind,
                ConditionFieldKey = rule.ConditionFieldKey,
                ConditionValue = rule.ConditionValue,
                NextStepKey = rule.NextStepKey
            }).ToList()
        };
    }

    public static BotChannelBindingDto ToDto(BotChannelBinding entity)
    {
        return new BotChannelBindingDto
        {
            Id = entity.Id,
            BotDefinitionId = entity.BotDefinitionId,
            ChannelType = entity.ChannelType,
            Presentation = entity.Presentation,
            BindingKey = entity.BindingKey,
            ConnectorName = entity.ConnectorName,
            ExternalBotId = entity.ExternalBotId,
            HasSecret = !entity.EncryptedSecretsBlob.IsNullOrWhiteSpace(),
            IsEnabled = entity.IsEnabled,
            CreationTime = entity.CreationTime,
            CreatorId = entity.CreatorId,
            LastModificationTime = entity.LastModificationTime,
            LastModifierId = entity.LastModifierId,
            DeletionTime = entity.DeletionTime,
            DeleterId = entity.DeleterId,
            IsDeleted = entity.IsDeleted
        };
    }

    public static BotSessionStateDto ToDto(BotSessionState entity)
    {
        return new BotSessionStateDto
        {
            Id = entity.Id,
            ChatSessionId = entity.ChatSessionId,
            BotDefinitionId = entity.BotDefinitionId,
            FlowId = entity.FlowId,
            FlowVersion = entity.FlowVersion,
            CurrentStepKey = entity.CurrentStepKey,
            CurrentStepIndex = entity.CurrentStepIndex,
            Status = entity.Status,
            ChannelType = entity.ChannelType,
            CreationTime = entity.CreationTime,
            CreatorId = entity.CreatorId,
            LastModificationTime = entity.LastModificationTime,
            LastModifierId = entity.LastModifierId,
            DeletionTime = entity.DeletionTime,
            DeleterId = entity.DeleterId,
            IsDeleted = entity.IsDeleted,
            Path = entity.Path.OrderBy(step => step.Sequence).Select(step => new BotSessionPathStepDto
            {
                Id = step.Id,
                Sequence = step.Sequence,
                StepKey = step.StepKey,
                EnteredAt = step.EnteredAt,
                LeftAt = step.LeftAt,
                Outcome = step.Outcome
            }).ToList(),
            Answers = entity.Answers.OrderBy(answer => answer.Sequence).Select(answer => new BotSessionAnswerDto
            {
                Id = answer.Id,
                Sequence = answer.Sequence,
                StepKey = answer.StepKey,
                QuestionMessageId = answer.QuestionMessageId,
                AnswerText = answer.AnswerText,
                SelectedOptionValue = answer.SelectedOptionValue,
                IsCustomAnswer = answer.IsCustomAnswer,
                AnsweredAt = answer.AnsweredAt
            }).ToList()
        };
    }
}
