using SufiChain.SufiPlatform.SufiCom.Chat.Bot;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace SufiChain.SufiPlatform.SufiForms.Integration;

/// <summary>
/// Reads a published form as a question script. Skip and Show stay on the form;
/// the bot snapshot only stores Next rules.
/// </summary>
public class FormQuestionCatalogReader : IFormQuestionCatalogReader, ITransientDependency
{
    private readonly IFormDefinitionRepository _forms;
    private readonly IAsyncQueryableExecuter _asyncExecuter;

    public FormQuestionCatalogReader(IFormDefinitionRepository forms, IAsyncQueryableExecuter asyncExecuter)
    {
        _forms = forms;
        _asyncExecuter = asyncExecuter;
    }

    public virtual async Task<QuestionScriptDto?> FindPublishedAsync(Guid formDefinitionId)
    {
        var query = (await _forms.GetQueryableAsync()).Where(form => form.Id == formDefinitionId);
        var form = await _asyncExecuter.FirstOrDefaultAsync(query);
        if (form == null || !form.IsActive || form.PublishState != FormPublishState.Published)
        {
            return null;
        }

        if (form.Fields.Count == 0)
        {
            await _forms.EnsureCollectionLoadedAsync(form, item => item.Fields);
        }

        var fields = form.Fields
            .Where(field => (int)field.FieldType < (int)FormFieldType.Section)
            .OrderBy(field => field.DisplayOrder)
            .ThenBy(field => field.Name)
            .ToList();

        var steps = new List<QuestionStepDto>(fields.Count);
        for (var index = 0; index < fields.Count; index++)
        {
            var field = fields[index];
            var options = FormFieldOptionsJson.Parse(field.OptionsJson);
            var stepType = MapStepType(field.FieldType, options.Options.Count);
            var choice = options.Options
                .Where(option => !string.IsNullOrWhiteSpace(option.Key))
                .Select(option => new QuestionOptionDto
                {
                    Value = option.Key.Trim(),
                    Label = string.IsNullOrWhiteSpace(option.Label) ? option.Key.Trim() : option.Label.Trim()
                })
                .ToList();
            if (stepType == BotIntakeStepType.Confirm && choice.Count == 0)
            {
                choice.Add(new QuestionOptionDto { Value = "true", Label = "true" });
                choice.Add(new QuestionOptionDto { Value = "false", Label = "false" });
            }

            steps.Add(new QuestionStepDto
            {
                Key = field.Name,
                Prompt = string.IsNullOrWhiteSpace(field.DisplayName) ? field.Name : field.DisplayName,
                StepType = stepType,
                AllowCustomAnswer = stepType is BotIntakeStepType.Text or BotIntakeStepType.Email or BotIntakeStepType.Phone or BotIntakeStepType.FileUpload,
                Required = stepType != BotIntakeStepType.Content && field.IsRequired,
                DefaultNextStepKey = index + 1 < fields.Count ? fields[index + 1].Name : null,
                Options = choice,
                Rules = field.BranchRules
                    .OrderBy(rule => rule.SortOrder)
                    .Select(rule => new QuestionRuleDto
                    {
                        Id = rule.Id,
                        SortOrder = rule.SortOrder,
                        ConditionKind = (BotBranchConditionKind)(int)rule.ConditionKind,
                        ConditionFieldKey = rule.ConditionFieldKey,
                        ConditionValue = rule.ConditionValue,
                        Action = MapAction(rule.Action),
                        TargetKey = rule.TargetKey
                    })
                    .ToList()
            });
        }

        return new QuestionScriptDto
        {
            Mode = QuestionRunMode.FormDriven,
            Steps = steps
        };
    }

    private static QuestionRuleAction MapAction(FormBranchAction action)
    {
        return action switch
        {
            FormBranchAction.Skip => QuestionRuleAction.Skip,
            FormBranchAction.Show => QuestionRuleAction.Show,
            _ => QuestionRuleAction.Next
        };
    }

    private static BotIntakeStepType MapStepType(FormFieldType fieldType, int optionCount)
    {
        return fieldType switch
        {
            FormFieldType.Email or FormFieldType.EmailList => BotIntakeStepType.Email,
            FormFieldType.Phone or FormFieldType.PhoneList => BotIntakeStepType.Phone,
            FormFieldType.File or FormFieldType.Files or FormFieldType.Image or FormFieldType.Images
                or FormFieldType.Document or FormFieldType.Video or FormFieldType.Audio or FormFieldType.Signature
                => BotIntakeStepType.FileUpload,
            FormFieldType.Boolean or FormFieldType.Checkbox or FormFieldType.Switch
                or FormFieldType.Consent or FormFieldType.TriState => BotIntakeStepType.Confirm,
            FormFieldType.ReadOnlyText or FormFieldType.HelpText or FormFieldType.Html or FormFieldType.Markdown
                => BotIntakeStepType.Content,
            FormFieldType.Select or FormFieldType.Radio or FormFieldType.Autocomplete
                or FormFieldType.CascadingSelect or FormFieldType.Status or FormFieldType.Priority
                or FormFieldType.Likert or FormFieldType.MultiSelect or FormFieldType.CheckboxGroup
                => optionCount > 0 ? BotIntakeStepType.QuestionCard : BotIntakeStepType.Text,
            _ => BotIntakeStepType.Text
        };
    }
}
