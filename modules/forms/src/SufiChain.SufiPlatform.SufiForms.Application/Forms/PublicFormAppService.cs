using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Etos;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Mapping;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

[AllowAnonymous]
public class PublicFormAppService : SufiApplicationService, IPublicFormAppService
{
    public const string PublicSourceModule = "cms";

    protected IFormDefinitionRepository DefinitionRepository { get; }
    protected IFormRecordRepository RecordRepository { get; }
    protected FormRecordManager RecordManager { get; }
    protected FormRecordValuesValidator Validator { get; }
    protected FormRecordIndexService IndexService { get; }
    protected IDistributedEventBus EventBus { get; }
    protected FormDefinitionToDtoMapper DefinitionMapper { get; } = new();

    public PublicFormAppService(
        IFormDefinitionRepository definitionRepository,
        IFormRecordRepository recordRepository,
        FormRecordManager recordManager,
        FormRecordValuesValidator validator,
        FormRecordIndexService indexService,
        IDistributedEventBus eventBus)
    {
        DefinitionRepository = definitionRepository;
        RecordRepository = recordRepository;
        RecordManager = recordManager;
        Validator = validator;
        IndexService = indexService;
        EventBus = eventBus;
        LocalizationResource = typeof(Localization.SufiFormsResource);
    }

    public virtual async Task<FormDefinitionDto?> GetPublishedByKeyAsync(string formKey)
    {
        var definition = await DefinitionRepository.FindByKeyAsync(formKey, includeDetails: true);
        return IsAcceptingPublicSubmissions(definition) ? DefinitionMapper.Map(definition!) : null;
    }

    public virtual async Task<FormRecordDto> SubmitAsync(string formKey, PublicFormSubmitInput input)
    {
        var definition = await DefinitionRepository.FindByKeyAsync(formKey, includeDetails: true);
        var refusal = PublicRefusalCode(definition);
        if (refusal.Length > 0)
        {
            throw new BusinessException(refusal).WithData("formKey", formKey);
        }

        var values = input.Values ?? new Dictionary<string, object?>();
        Validator.Validate(definition!, values);

        var record = await RecordManager.CreateAsync(
            definition!,
            values,
            CurrentTenant.Id,
            PublicSourceModule);

        await RecordRepository.InsertAsync(record, autoSave: true);
        await IndexService.UpsertAsync(record, definition!, values);
        await EventBus.PublishAsync(new FormRecordCreatedEto
        {
            FormRecordId = record.Id,
            FormDefinitionId = record.FormDefinitionId,
            FormKey = record.FormKey,
            SchemaVersion = record.SchemaVersion,
            TenantId = record.TenantId,
            CreatorId = CurrentUser.Id,
            SourceModule = record.SourceModule,
            OccurredAt = Clock.Now
        });

        return MapRecord(record);
    }

    protected virtual bool IsAcceptingPublicSubmissions(FormDefinition? definition) =>
        PublicRefusalCode(definition).Length == 0;

    protected static string PublicRefusalCode(FormDefinition? definition)
    {
        if (definition == null)
        {
            return SufiFormsErrorCodes.FormDefinitionNotFound;
        }

        if (definition.PublishState == FormPublishState.Archived)
        {
            return SufiFormsErrorCodes.FormDefinitionArchived;
        }

        if (definition.PublishState != FormPublishState.Published)
        {
            return SufiFormsErrorCodes.FormDefinitionNotPublished;
        }

        if (!definition.IsActive)
        {
            return SufiFormsErrorCodes.FormDefinitionInactive;
        }

        if (!definition.AllowAnonymousPublic)
        {
            return SufiFormsErrorCodes.FormNotOpenToPublic;
        }

        return string.Empty;
    }

    protected virtual FormRecordDto MapRecord(FormRecord record)
    {
        var values = string.IsNullOrWhiteSpace(record.ValuesJson)
            ? new Dictionary<string, object?>()
            : JsonSerializer.Deserialize<Dictionary<string, object?>>(record.ValuesJson) ?? new();

        return new FormRecordDto
        {
            Id = record.Id,
            FormDefinitionId = record.FormDefinitionId,
            FormKey = record.FormKey,
            SchemaVersion = record.SchemaVersion,
            Values = values,
            SourceModule = record.SourceModule,
            ExternalReference = record.ExternalReference
        };
    }
}
