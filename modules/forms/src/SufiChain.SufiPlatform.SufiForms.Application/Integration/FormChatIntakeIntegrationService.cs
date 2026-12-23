using System.Globalization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Integration;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiForms.Integration;

public class FormChatIntakeIntegrationService : SufiApplicationService, IFormChatIntakeIntegrationService
{
    private readonly IFormDefinitionRepository _definitionRepository;
    private readonly IFormRecordRepository _recordRepository;
    private readonly IFormRecordIntegrationService _records;

    public FormChatIntakeIntegrationService(
        IFormDefinitionRepository definitionRepository,
        IFormRecordRepository recordRepository,
        IFormRecordIntegrationService records)
    {
        _definitionRepository = definitionRepository;
        _recordRepository = recordRepository;
        _records = records;
    }

    public virtual async Task<FormChatIntakeProgressDto> GetProgressAsync(
        Guid formDefinitionId,
        List<FormChatIntakeAnswerDto> answers)
    {
        var definition = await LoadAsync(formDefinitionId);
        var progress = FormChatIntakeWalker.Read(definition, ToGiven(answers));
        return Map(progress);
    }

    public virtual async Task<FormChatIntakeSubmissionDto> SubmitAsync(
        Guid formDefinitionId,
        List<FormChatIntakeAnswerDto> answers,
        Guid? chatSessionId = null)
    {
        var definition = await LoadAsync(formDefinitionId);
        var progress = FormChatIntakeWalker.Read(definition, ToGiven(answers));
        if (!progress.IsComplete)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormRecordRequiredFieldMissing)
                .WithData("field", progress.Question?.FieldKey ?? string.Empty);
        }

        var values = new Dictionary<string, object?>();
        foreach (var answer in progress.Answers)
        {
            var field = definition.FindField(answer.FieldKey);
            if (field == null || string.IsNullOrWhiteSpace(answer.Text))
            {
                continue;
            }

            values[field.Name] = Coerce(field, answer.Text);
        }

        var record = await _records.CreateAsync(definition.Key, new CreateUpdateFormRecordDto
        {
            Values = values,
            SourceModule = "SufiHelpDesk.LiveChat",
            ChatSessionId = chatSessionId
        });

        return new FormChatIntakeSubmissionDto
        {
            FormRecordId = record.Id,
            FormKey = record.FormKey,
            Answers = progress.Answers
                .Where(item => !string.IsNullOrWhiteSpace(item.Text))
                .Select(item => new FormChatIntakeStoredAnswerDto
                {
                    FieldKey = item.FieldKey,
                    Text = item.Text
                })
                .ToList()
        };
    }

    public virtual async Task LinkChatSessionAsync(Guid formRecordId, Guid chatSessionId)
    {
        if (formRecordId == Guid.Empty || chatSessionId == Guid.Empty)
        {
            return;
        }

        var record = await _recordRepository.GetAsync(formRecordId);
        record.SetChatSessionId(chatSessionId);
        await _recordRepository.UpdateAsync(record, autoSave: true);
    }

    private async Task<FormDefinition> LoadAsync(Guid formDefinitionId)
    {
        if (formDefinitionId == Guid.Empty)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionNotFound);
        }

        FormDefinition definition;
        try
        {
            definition = await _definitionRepository.GetAsync(formDefinitionId);
        }
        catch (EntityNotFoundException)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionNotFound);
        }

        if (definition.PublishState == FormPublishState.Archived)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionArchived)
                .WithData("formKey", definition.Key);
        }

        if (definition.PublishState != FormPublishState.Published)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionNotPublished)
                .WithData("formKey", definition.Key);
        }

        if (!definition.IsActive)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionInactive)
                .WithData("formKey", definition.Key);
        }

        return definition;
    }

    private static List<FormChatIntakeGiven> ToGiven(List<FormChatIntakeAnswerDto>? answers)
    {
        return (answers ?? new List<FormChatIntakeAnswerDto>())
            .Select(item => new FormChatIntakeGiven(
                item.FieldKey ?? string.Empty,
                item.Text,
                item.SelectedOptionKey,
                item.IsCustomAnswer))
            .ToList();
    }

    private static FormChatIntakeProgressDto Map(FormChatIntakeProgress progress)
    {
        return new FormChatIntakeProgressDto
        {
            IsComplete = progress.IsComplete,
            Question = progress.Question == null
                ? null
                : new FormChatIntakeQuestionDto
                {
                    FieldKey = progress.Question.FieldKey,
                    Prompt = progress.Question.Prompt,
                    IsRequired = progress.Question.IsRequired,
                    AllowCustomAnswer = progress.Question.AllowCustomAnswer,
                    Options = progress.Question.Options
                        .Select(option => new FormChatIntakeOptionDto
                        {
                            Key = option.Key,
                            Label = option.Label
                        })
                        .ToList()
                },
            Answers = progress.Answers
                .Select(item => new FormChatIntakeStoredAnswerDto
                {
                    FieldKey = item.FieldKey,
                    Text = item.Text
                })
                .ToList()
        };
    }

    private static object Coerce(FormField field, string text)
    {
        var trimmed = text.Trim();
        switch (field.FieldType)
        {
            case FormFieldType.Boolean:
            case FormFieldType.Checkbox:
            case FormFieldType.Switch:
            case FormFieldType.Consent:
                if (bool.TryParse(trimmed, out var boolean))
                {
                    return boolean;
                }

                if (trimmed is "1" or "yes" or "y")
                {
                    return true;
                }

                if (trimmed is "0" or "no" or "n")
                {
                    return false;
                }

                throw new BusinessException(SufiFormsErrorCodes.FormRecordFieldTypeMismatch)
                    .WithData("field", field.Name)
                    .WithData("expected", "boolean");

            case FormFieldType.Integer:
            case FormFieldType.Year:
                if (!long.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer))
                {
                    throw new BusinessException(SufiFormsErrorCodes.FormRecordFieldTypeMismatch)
                        .WithData("field", field.Name)
                        .WithData("expected", "integer");
                }

                return integer;

            case FormFieldType.Decimal:
            case FormFieldType.Percentage:
            case FormFieldType.Slider:
            case FormFieldType.Rating:
            case FormFieldType.Progress:
                if (!decimal.TryParse(trimmed, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                {
                    throw new BusinessException(SufiFormsErrorCodes.FormRecordFieldTypeMismatch)
                        .WithData("field", field.Name)
                        .WithData("expected", "number");
                }

                return number;

            default:
                return trimmed;
        }
    }
}
