using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.SufiForms.Records;

[Authorize(SufiFormsPermissions.Records.Default)]
public class FormRecordAppService : SufiApplicationService, IFormRecordAppService
{
    protected IFormRecordRepository RecordRepository { get; }
    protected IFormDefinitionRepository DefinitionRepository { get; }
    protected FormRecordManager RecordManager { get; }
    protected FormRecordValuesValidator Validator { get; }
    protected FormRecordIndexService IndexService { get; }
    protected IFormRecordIndexRepository IndexRepository { get; }
    protected ITagLinkAppService TagLinkAppService { get; }
    protected ITagRepository TagRepository { get; }
    protected IDistributedEventBus EventBus { get; }
    protected FormRecordOrganizationUnitDisplay OrganizationUnitDisplay { get; }

    public FormRecordAppService(
        IFormRecordRepository recordRepository,
        IFormDefinitionRepository definitionRepository,
        FormRecordManager recordManager,
        FormRecordValuesValidator validator,
        FormRecordIndexService indexService,
        IFormRecordIndexRepository indexRepository,
        ITagLinkAppService tagLinkAppService,
        ITagRepository tagRepository,
        IDistributedEventBus eventBus,
        FormRecordOrganizationUnitDisplay organizationUnitDisplay)
    {
        RecordRepository = recordRepository;
        DefinitionRepository = definitionRepository;
        RecordManager = recordManager;
        Validator = validator;
        IndexService = indexService;
        IndexRepository = indexRepository;
        TagLinkAppService = tagLinkAppService;
        TagRepository = tagRepository;
        EventBus = eventBus;
        OrganizationUnitDisplay = organizationUnitDisplay;
        LocalizationResource = typeof(Localization.SufiFormsResource);
    }

    public virtual async Task<FormRecordDto> GetAsync(Guid id)
    {
        var record = await RecordRepository.GetAsync(id);
        var dto = MapToDto(record);
        var definition = await DefinitionRepository.GetByKeyAsync(record.FormKey, includeDetails: true);
        await OrganizationUnitDisplay.ApplyAsync(definition, [dto]);
        return dto;
    }

    public virtual async Task<PagedResultDto<FormRecordDto>> QueryAsync(string formKey, FormQueryInput input)
    {
        var definition = await DefinitionRepository.GetByKeyAsync(formKey, includeDetails: true);
        ValidateQueryInput(definition, input);

        HashSet<Guid>? matchedIds = null;

        foreach (var filter in input.Filters)
        {
            List<Guid> ids;

            if (string.Equals(filter.Field, "tagId", StringComparison.OrdinalIgnoreCase))
            {
                if (!Guid.TryParse(filter.Value, out var tagId))
                {
                    throw new BusinessException(SufiFormsErrorCodes.QueryOperatorNotSupported)
                        .WithData("field", filter.Field);
                }

                var links = await TagLinkAppService.GetLinksByTagAsync(tagId);
                ids = links
                    .Where(l => string.Equals(l.EntityType, SufiFormsConsts.TagLinkEntityType, StringComparison.Ordinal))
                    .Select(l => l.EntityId)
                    .Distinct()
                    .ToList();
            }
            else if (string.Equals(filter.Field, "tagName", StringComparison.OrdinalIgnoreCase))
            {
                var scope = string.IsNullOrWhiteSpace(definition.TagScope)
                    ? SufiFormsConsts.DefaultTagScope
                    : definition.TagScope;
                var tag = await TagRepository.FindByNameAsync(
                    scope,
                    (filter.Value ?? string.Empty).Trim().ToUpperInvariant(),
                    CurrentTenant.Id);
                if (tag == null)
                {
                    ids = [];
                }
                else
                {
                    var links = await TagLinkAppService.GetLinksByTagAsync(tag.Id);
                    ids = links
                        .Where(l => string.Equals(l.EntityType, SufiFormsConsts.TagLinkEntityType, StringComparison.Ordinal))
                        .Select(l => l.EntityId)
                        .Distinct()
                        .ToList();
                }
            }
            else
            {
                ids = await IndexRepository.FindRecordIdsByFilterAsync(
                    formKey, filter.Field, filter.Op, filter.Value);
            }

            matchedIds = matchedIds == null
                ? ids.ToHashSet()
                : matchedIds.Intersect(ids).ToHashSet();
        }

        List<FormRecord> records;
        long totalCount;

        if (matchedIds != null)
        {
            var idList = matchedIds.ToList();
            totalCount = idList.Count;
            var pageIds = idList
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount)
                .ToList();

            records = [];
            foreach (var id in pageIds)
            {
                records.Add(await RecordRepository.GetAsync(id));
            }
        }
        else
        {
            records = await RecordRepository.GetListByFormKeyAsync(
                formKey,
                skipCount: input.SkipCount,
                maxResultCount: input.MaxResultCount,
                sorting: input.SortField != null ? $"{input.SortField} {input.SortDirection}" : null);

            totalCount = await RecordRepository.GetCountByFormKeyAsync(formKey);
        }

        var items = records.Select(MapToDto).ToList();
        await OrganizationUnitDisplay.ApplyAsync(definition, items);
        return new PagedResultDto<FormRecordDto>(totalCount, items);
    }

    [Authorize(SufiFormsPermissions.Records.Create)]
    public virtual async Task<FormRecordDto> CreateAsync(string formKey, CreateUpdateFormRecordDto input)
    {
        var definition = await DefinitionRepository.GetByKeyAsync(formKey, includeDetails: true);
        NormalizeLookupValues(definition, input.Values);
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
        await SyncTagLinksAsync(definition, record.Id, input.Values);

        await EventBus.PublishAsync(new Etos.FormRecordCreatedEto
        {
            FormRecordId = record.Id,
            FormDefinitionId = record.FormDefinitionId,
            FormKey = record.FormKey,
            SchemaVersion = record.SchemaVersion,
            TenantId = record.TenantId,
            CreatorId = CurrentUser.Id,
            SourceModule = record.SourceModule,
            ExternalReference = record.ExternalReference,
            WorkflowInstanceId = record.WorkflowInstanceId,
            ChatSessionId = record.ChatSessionId,
            OccurredAt = Clock.Now
        });

        var created = MapToDto(record);
        await OrganizationUnitDisplay.ApplyAsync(definition, [created]);
        return created;
    }

    [Authorize(SufiFormsPermissions.Records.Edit)]
    public virtual async Task<FormRecordDto> UpdateAsync(Guid id, CreateUpdateFormRecordDto input)
    {
        var record = await RecordRepository.GetAsync(id);
        var definition = await DefinitionRepository.GetAsync(record.FormDefinitionId, includeDetails: true);
        NormalizeLookupValues(definition, input.Values);
        Validator.Validate(definition, input.Values);

        await RecordManager.UpdateAsync(record, definition, input.Values);
        if (input.ChatSessionId.HasValue)
        {
            record.SetChatSessionId(input.ChatSessionId);
        }
        await RecordRepository.UpdateAsync(record, autoSave: false);
        await IndexService.UpsertAsync(record, definition, input.Values);
        await CurrentUnitOfWork!.SaveChangesAsync();
        await SyncTagLinksAsync(definition, record.Id, input.Values);

        await EventBus.PublishAsync(new Etos.FormRecordUpdatedEto
        {
            FormRecordId = record.Id,
            FormDefinitionId = record.FormDefinitionId,
            FormKey = record.FormKey,
            SchemaVersion = record.SchemaVersion,
            TenantId = record.TenantId,
            LastModifierId = CurrentUser.Id,
            OccurredAt = Clock.Now
        });

        var updated = MapToDto(record);
        await OrganizationUnitDisplay.ApplyAsync(definition, [updated]);
        return updated;
    }

    [Authorize(SufiFormsPermissions.Records.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await IndexService.DeleteAsync(id);
        await RecordRepository.DeleteAsync(id, autoSave: true);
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
            ChatSessionId = record.ChatSessionId
                ?? (Guid.TryParse(record.ExternalReference, out var linkedSession) ? linkedSession : null),
            CreationTime = record.CreationTime,
            CreatorId = record.CreatorId,
            LastModificationTime = record.LastModificationTime,
            LastModifierId = record.LastModifierId,
            IsDeleted = record.IsDeleted,
            DeletionTime = record.DeletionTime,
            DeleterId = record.DeleterId
        };
    }

    protected virtual void ValidateQueryInput(FormDefinition definition, FormQueryInput input)
    {
        var indexableNames = definition.Fields
            .Where(f => f.IsIndexable)
            .Select(f => f.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var specialFilters = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "tagId", "tagName" };

        foreach (var filter in input.Filters)
        {
            if (specialFilters.Contains(filter.Field))
            {
                continue;
            }

            if (!indexableNames.Contains(filter.Field))
            {
                throw new BusinessException(SufiFormsErrorCodes.QueryFilterOnNonIndexableField)
                    .WithData("field", filter.Field);
            }

            var validOps = new[] { "eq", "neq", "gt", "gte", "lt", "lte", "contains", "in" };
            if (!validOps.Contains(filter.Op, StringComparer.OrdinalIgnoreCase))
            {
                throw new BusinessException(SufiFormsErrorCodes.QueryOperatorNotSupported)
                    .WithData("op", filter.Op);
            }
        }

        if (!string.IsNullOrWhiteSpace(input.SortField) && !indexableNames.Contains(input.SortField))
        {
            throw new BusinessException(SufiFormsErrorCodes.QuerySortOnNonIndexableField)
                .WithData("field", input.SortField);
        }
    }

    protected virtual void NormalizeLookupValues(FormDefinition definition, Dictionary<string, object?> values)
    {
        foreach (var field in definition.Fields.Where(f =>
                     f.FieldType is FormFieldType.Tag or FormFieldType.Tags))
        {
            if (!values.TryGetValue(field.Name, out var raw) || raw == null)
            {
                continue;
            }

            if (field.FieldType == FormFieldType.Tag)
            {
                values[field.Name] = ExtractGuid(raw);
            }
            else
            {
                values[field.Name] = ExtractGuidList(raw);
            }
        }
    }

    protected virtual async Task SyncTagLinksAsync(
        FormDefinition definition,
        Guid formRecordId,
        Dictionary<string, object?> values)
    {
        var tagFields = definition.Fields
            .Where(f => f.FieldType is FormFieldType.Tag or FormFieldType.Tags)
            .ToList();

        if (tagFields.Count == 0)
        {
            return;
        }

        var tagIds = new HashSet<Guid>();
        foreach (var field in tagFields)
        {
            if (!values.TryGetValue(field.Name, out var raw) || raw == null)
            {
                continue;
            }

            if (field.FieldType == FormFieldType.Tag)
            {
                var id = ExtractGuid(raw);
                if (id.HasValue)
                {
                    tagIds.Add(id.Value);
                }
            }
            else
            {
                foreach (var id in ExtractGuidList(raw))
                {
                    tagIds.Add(id);
                }
            }
        }

        var scope = string.IsNullOrWhiteSpace(definition.TagScope)
            ? SufiFormsConsts.DefaultTagScope
            : definition.TagScope;

        var currentTags = await TagLinkAppService.GetTagsByEntityAsync(new EntityTagQueryInput
        {
            EntityId = formRecordId,
            EntityType = SufiFormsConsts.TagLinkEntityType
        });

        var currentScopeTagIds = currentTags
            .Where(x => string.Equals(x.Scope, scope, StringComparison.Ordinal))
            .Select(x => x.Id)
            .ToHashSet();

        foreach (var tagId in tagIds.Except(currentScopeTagIds))
        {
            await TagLinkAppService.AssignAsync(new AssignTagDto
            {
                TagId = tagId,
                EntityId = formRecordId,
                EntityType = SufiFormsConsts.TagLinkEntityType
            });
        }

        foreach (var tagId in currentScopeTagIds.Except(tagIds))
        {
            await TagLinkAppService.UnassignAsync(new AssignTagDto
            {
                TagId = tagId,
                EntityId = formRecordId,
                EntityType = SufiFormsConsts.TagLinkEntityType
            });
        }
    }

    private static Guid? ExtractGuid(object raw)
    {
        if (raw is Guid guid)
        {
            return guid;
        }

        if (raw is TagDto tagDto)
        {
            return tagDto.Id;
        }

        if (raw is JsonElement je)
        {
            if (je.ValueKind == JsonValueKind.String && Guid.TryParse(je.GetString(), out var fromString))
            {
                return fromString;
            }

            if (je.ValueKind == JsonValueKind.Object &&
                je.TryGetProperty("id", out var idProp) &&
                Guid.TryParse(idProp.ToString(), out var fromObj))
            {
                return fromObj;
            }
        }

        if (raw is IDictionary<string, object?> dict &&
            dict.TryGetValue("id", out var idVal) &&
            Guid.TryParse(idVal?.ToString(), out var fromDict))
        {
            return fromDict;
        }

        return Guid.TryParse(raw.ToString(), out var parsed) ? parsed : null;
    }

    private static List<Guid> ExtractGuidList(object raw)
    {
        if (raw is IEnumerable<Guid> guids)
        {
            return guids.Distinct().ToList();
        }

        if (raw is IEnumerable<object> objects)
        {
            return objects
                .Select(ExtractGuid)
                .Where(g => g.HasValue)
                .Select(g => g!.Value)
                .Distinct()
                .ToList();
        }

        if (raw is JsonElement je && je.ValueKind == JsonValueKind.Array)
        {
            return je.EnumerateArray()
                .Select(e => ExtractGuid(e))
                .Where(g => g.HasValue)
                .Select(g => g!.Value)
                .Distinct()
                .ToList();
        }

        var single = ExtractGuid(raw);
        return single.HasValue ? [single.Value] : [];
    }
}
