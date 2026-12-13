using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Integration;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using System.Text.Json;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.SufiForms.Integration;

public class FormRecordIntegrationService : SufiApplicationService, IFormRecordIntegrationService
{
    protected IFormRecordRepository RecordRepository { get; }
    protected IFormDefinitionRepository DefinitionRepository { get; }
    protected FormRecordManager RecordManager { get; }
    protected FormRecordValuesValidator Validator { get; }
    protected FormRecordIndexService IndexService { get; }
    protected IDistributedEventBus EventBus { get; }

    public FormRecordIntegrationService(
        IFormRecordRepository recordRepository,
        IFormDefinitionRepository definitionRepository,
        FormRecordManager recordManager,
        FormRecordValuesValidator validator,
        FormRecordIndexService indexService,
        IDistributedEventBus eventBus)
    {
        RecordRepository = recordRepository;
        DefinitionRepository = definitionRepository;
        RecordManager = recordManager;
        Validator = validator;
        IndexService = indexService;
        EventBus = eventBus;
        LocalizationResource = typeof(Localization.SufiFormsResource);
    }

    public virtual async Task<FormRecordDto?> FindAsync(Guid id)
    {
        var entity = await RecordRepository.FindAsync(id);
        return entity == null ? null : MapToDto(entity);
    }

    public virtual async Task<FormRecordDto> CreateAsync(string formKey, CreateUpdateFormRecordDto input)
    {
        var definition = await DefinitionRepository.GetByKeyAsync(formKey, includeDetails: true);
        Validator.Validate(definition, input.Values);

        var record = await RecordManager.CreateAsync(
            definition,
            input.Values,
            CurrentTenant.Id,
            input.SourceModule,
            input.ExternalReference,
            input.WorkflowInstanceId,
            input.ChatSessionId);

        await RecordRepository.InsertAsync(record, autoSave: false);
        await IndexService.UpsertAsync(record, definition, input.Values);
        await CurrentUnitOfWork!.SaveChangesAsync();

        await EventBus.PublishAsync(new Etos.FormRecordCreatedEto
        {
            FormRecordId = record.Id,
            FormDefinitionId = record.FormDefinitionId,
            FormKey = record.FormKey,
            SchemaVersion = record.SchemaVersion,
            TenantId = record.TenantId,
            SourceModule = record.SourceModule,
            ExternalReference = record.ExternalReference,
            WorkflowInstanceId = record.WorkflowInstanceId,
            ChatSessionId = record.ChatSessionId,
            OccurredAt = Clock.Now
        });

        return MapToDto(record);
    }

    public virtual async Task<FormRecordDto> UpsertByExternalReferenceAsync(string formKey, CreateUpdateFormRecordDto input)
    {
        if (string.IsNullOrWhiteSpace(input.ExternalReference))
        {
            return await CreateAsync(formKey, input);
        }

        var existing = await RecordRepository.GetByExternalReferenceAsync(formKey, input.ExternalReference);
        var current = existing.FirstOrDefault();
        if (current == null)
        {
            return await CreateAsync(formKey, input);
        }

        var definition = await DefinitionRepository.GetByKeyAsync(formKey, includeDetails: true);
        Validator.Validate(definition, input.Values);
        await RecordManager.UpdateAsync(current, definition, input.Values);
        current.SetSourceModule(input.SourceModule);
        await RecordRepository.UpdateAsync(current, autoSave: false);
        await IndexService.UpsertAsync(current, definition, input.Values);
        await CurrentUnitOfWork!.SaveChangesAsync();

        await EventBus.PublishAsync(new Etos.FormRecordUpdatedEto
        {
            FormRecordId = current.Id,
            FormDefinitionId = current.FormDefinitionId,
            FormKey = current.FormKey,
            SchemaVersion = current.SchemaVersion,
            TenantId = current.TenantId,
            LastModifierId = CurrentUser.Id,
            OccurredAt = Clock.Now
        });

        return MapToDto(current);
    }

    public virtual async Task<List<FormRecordDto>> GetByExternalReferenceAsync(string formKey, string externalReference)
    {
        var records = await RecordRepository.GetByExternalReferenceAsync(formKey, externalReference);
        return records.Select(MapToDto).ToList();
    }

    public virtual async Task<List<FormRecordDto>> GetByWorkflowInstanceAsync(Guid workflowInstanceId)
    {
        var records = await RecordRepository.GetByWorkflowInstanceAsync(workflowInstanceId);
        return records.Select(MapToDto).ToList();
    }

    protected virtual FormRecordDto MapToDto(FormRecord record)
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
            ExternalReference = record.ExternalReference,
            WorkflowInstanceId = record.WorkflowInstanceId,
            ChatSessionId = record.ChatSessionId,
            CreationTime = record.CreationTime,
            CreatorId = record.CreatorId,
            LastModificationTime = record.LastModificationTime,
            LastModifierId = record.LastModifierId,
            IsDeleted = record.IsDeleted,
            DeletionTime = record.DeletionTime,
            DeleterId = record.DeleterId
        };
    }
}
