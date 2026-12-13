using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Questions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;

public static class QuestionScriptMapper
{
    public static QuestionScript FromFlow(BotIntakeFlow flow, QuestionRunMode mode)
    {
        var ordered = flow.Steps.OrderBy(step => step.SortOrder).ThenBy(step => step.Key).ToList();
        return new QuestionScript
        {
            Mode = mode,
            Steps = ordered.Select(step => new QuestionStep
            {
                Key = step.Key,
                Prompt = step.Prompt,
                StepType = step.StepType,
                AllowCustomAnswer = step.AllowCustomAnswer || AcceptsTypedAnswer(step.StepType),
                Required = step.StepType != BotIntakeStepType.Content,
                DefaultNextStepKey = step.DefaultNextStepKey,
                Options = step.Options
                    .OrderBy(option => option.SortOrder)
                    .Select(option => new QuestionOption
                    {
                        Value = option.Value,
                        Label = option.Label,
                        NextStepKey = option.NextStepKey
                    })
                    .ToList(),
                Rules = step.BranchRules
                    .OrderBy(rule => rule.SortOrder)
                    .Select(rule => new QuestionRule
                    {
                        Id = rule.Id,
                        SortOrder = rule.SortOrder,
                        ConditionKind = rule.ConditionKind,
                        ConditionFieldKey = rule.ConditionFieldKey,
                        ConditionValue = rule.ConditionValue,
                        Action = QuestionRuleAction.Next,
                        TargetKey = rule.NextStepKey
                    })
                    .ToList()
            }).ToList()
        };
    }

    public static QuestionScript FromDto(QuestionScriptDto dto)
    {
        return new QuestionScript
        {
            Mode = dto.Mode,
            Steps = dto.Steps.Select(step => new QuestionStep
            {
                Key = step.Key,
                Prompt = step.Prompt,
                StepType = step.StepType,
                AllowCustomAnswer = step.AllowCustomAnswer,
                Required = step.Required,
                DefaultNextStepKey = step.DefaultNextStepKey,
                Options = step.Options.Select(option => new QuestionOption
                {
                    Value = option.Value,
                    Label = option.Label,
                    NextStepKey = option.NextStepKey
                }).ToList(),
                Rules = step.Rules.Select(rule => new QuestionRule
                {
                    Id = rule.Id == Guid.Empty ? Guid.NewGuid() : rule.Id,
                    SortOrder = rule.SortOrder,
                    ConditionKind = rule.ConditionKind,
                    ConditionFieldKey = rule.ConditionFieldKey,
                    ConditionValue = rule.ConditionValue,
                    Action = rule.Action,
                    TargetKey = rule.TargetKey
                }).ToList()
            }).ToList()
        };
    }

    public static bool AcceptsTypedAnswer(BotIntakeStepType stepType)
    {
        return stepType is BotIntakeStepType.Text or BotIntakeStepType.Email or BotIntakeStepType.Phone or BotIntakeStepType.FileUpload;
    }

    public static QuestionScript OverlaySkipRules(QuestionScript snapshot, QuestionScript? form)
    {
        if (form == null)
        {
            return snapshot;
        }

        return new QuestionScript
        {
            Mode = QuestionRunMode.FormDriven,
            Steps = snapshot.Steps.Select(step =>
            {
                var match = form.Find(step.Key);
                var skipRules = match?.Rules.Where(rule => rule.Action != QuestionRuleAction.Next).ToList()
                    ?? new List<QuestionRule>();
                return new QuestionStep
                {
                    Key = step.Key,
                    Prompt = step.Prompt,
                    StepType = step.StepType,
                    AllowCustomAnswer = step.AllowCustomAnswer,
                    Required = step.Required,
                    DefaultNextStepKey = step.DefaultNextStepKey,
                    Options = step.Options,
                    Rules = step.Rules.Concat(skipRules).ToList()
                };
            }).ToList()
        };
    }
}
