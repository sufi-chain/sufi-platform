using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiForms.Etos;
using SufiChain.SufiPlatform.SufiForms.Features;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.ObjectMapping;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

[Authorize(SufiFormsPermissions.Forms.Default)]
public class FormDefinitionAppService : SufiApplicationService, IFormDefinitionAppService
{
    protected IFormDefinitionRepository Repository { get; }
    protected FormDefinitionManager Manager { get; }
    protected FormSchemaCache SchemaCache { get; }
    protected IDistributedEventBus EventBus { get; }

    public FormDefinitionAppService(
        IFormDefinitionRepository repository,
        FormDefinitionManager manager,
        FormSchemaCache schemaCache,
        IDistributedEventBus eventBus)
    {
        Repository = repository;
        Manager = manager;
        SchemaCache = schemaCache;
        EventBus = eventBus;
        LocalizationResource = typeof(Localization.SufiFormsResource);
    }

    public virtual async Task<PagedResultDto<FormDefinitionListItemDto>> GetListAsync(GetFormDefinitionsInput input)
    {
        var totalCount = await Repository.GetPagedCountAsync(
            input.Filter,
            input.PublishState,
            input.IsActive);

        var items = await Repository.GetPagedListAsync(
            input.Filter,
            input.PublishState,
            input.IsActive,
            input.SkipCount,
            input.MaxResultCount,
            includeDetails: true);

        return new PagedResultDto<FormDefinitionListItemDto>(
            totalCount,
            items.Select(MapToListItem).ToList());
    }

    public virtual async Task<FormDefinitionDto> GetAsync(Guid id)
    {
        var entity = await Repository.GetAsync(id, includeDetails: true);
        return MapToDto(entity);
    }

    public virtual async Task<FormDefinitionDto> GetByKeyAsync(string formKey)
    {
        var entity = await Repository.GetByKeyAsync(formKey, includeDetails: true);
        return MapToDto(entity);
    }

    [Authorize(SufiFormsPermissions.Forms.Create)]
    public virtual async Task<FormDefinitionDto> CreateAsync(CreateUpdateFormDefinitionDto input)
    {
        await AssertNotOverFormLimitAsync();
        var definition = await Manager.CreateAsync(
            input.Key,
            input.Name,
            input.DisplayName,
            CurrentTenant.Id);

        definition.SetDescription(input.Description)
                   .SetTagScope(input.TagScope)
                   .SetActive(input.IsActive)
                   .SetAllowAnonymousPublic(input.AllowAnonymousPublic);

        SyncFields(definition, input.Fields);
        SyncPages(definition, input.Pages);
        definition.ValidateBranchGraph();

        await Repository.InsertAsync(definition, autoSave: true);
        return MapToDto(definition);
    }

    protected virtual async Task AssertNotOverFormLimitAsync()
    {
        var limit = await GetFeatureIntAsync(SufiFormsFeatures.MaxForms);
        if (limit <= 0)
        {
            return;
        }

        var current = await Repository.GetPagedCountAsync();
        if (current >= limit)
        {
            throw new BusinessException(SufiFormsErrorCodes.MaxFormsReached)
                .WithData("Limit", limit);
        }
    }

    protected virtual async Task<int> GetFeatureIntAsync(string name)
    {
        var raw = await FeatureChecker.GetOrNullAsync(name);
        return int.TryParse(raw, out var value) ? value : 0;
    }

    [Authorize(SufiFormsPermissions.Forms.Edit)]
    public virtual async Task<FormDefinitionDto> UpdateAsync(Guid id, CreateUpdateFormDefinitionDto input)
    {
        var definition = await Repository.GetAsync(id, includeDetails: true);

        if (!string.Equals(definition.Key, input.Key, StringComparison.OrdinalIgnoreCase))
        {
            await Manager.ChangeKeyAsync(definition, input.Key);
        }

        definition.SetName(input.Name)
                   .SetDisplayName(input.DisplayName)
                   .SetDescription(input.Description)
                   .SetTagScope(input.TagScope)
                   .SetActive(input.IsActive)
                   .SetAllowAnonymousPublic(input.AllowAnonymousPublic);

        SyncFields(definition, input.Fields);
        SyncPages(definition, input.Pages);
        definition.ValidateBranchGraph();

        await Repository.UpdateAsync(definition, autoSave: true);
        return MapToDto(definition);
    }

    [Authorize(SufiFormsPermissions.Forms.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await Repository.DeleteAsync(id, autoSave: true);
    }

    [Authorize(SufiFormsPermissions.Forms.Publish)]
    public virtual async Task<FormDefinitionDto> PublishAsync(Guid id)
    {
        var definition = await Repository.GetAsync(id, includeDetails: true);
        await Manager.PublishAsync(definition);
        await Repository.UpdateAsync(definition, autoSave: true);
        await SchemaCache.InvalidateAsync(definition.Key);
        await EventBus.PublishAsync(new FormDefinitionPublishedEto
        {
            FormDefinitionId = definition.Id,
            FormKey = definition.Key,
            SchemaVersion = definition.SchemaVersion,
            TenantId = definition.TenantId,
            OccurredAt = Clock.Now
        });
        return MapToDto(definition);
    }

    [Authorize(SufiFormsPermissions.Forms.Publish)]
    public virtual async Task<FormDefinitionDto> ArchiveAsync(Guid id)
    {
        var definition = await Repository.GetAsync(id, includeDetails: true);
        await Manager.ArchiveAsync(definition);
        await Repository.UpdateAsync(definition, autoSave: true);
        await SchemaCache.InvalidateAsync(definition.Key);
        return MapToDto(definition);
    }

    [Authorize(SufiFormsPermissions.Forms.Publish)]
    public virtual async Task<FormDefinitionDto> UnpublishAsync(Guid id)
    {
        var definition = await Repository.GetAsync(id, includeDetails: true);
        await Manager.UnpublishAsync(definition);
        await Repository.UpdateAsync(definition, autoSave: true);
        await SchemaCache.InvalidateAsync(definition.Key);
        return MapToDto(definition);
    }

    public virtual async Task<CreateUpdateFormDefinitionDto> ExportDefinitionAsync(Guid id)
    {
        var definition = await GetAsync(id);
        return new CreateUpdateFormDefinitionDto
        {
            Key = definition.Key,
            Name = definition.Name,
            DisplayName = definition.DisplayName,
            Description = definition.Description,
            TagScope = definition.TagScope,
            IsActive = definition.IsActive,
            AllowAnonymousPublic = definition.AllowAnonymousPublic,
            Fields = definition.Fields.Select(CreateUpdateFormFieldDto.From).ToList(),
            Pages = definition.Pages.Select(CreateUpdateFormPageDto.From).ToList()
        };
    }

    [Authorize(SufiFormsPermissions.Forms.Create)]
    public virtual Task<FormDefinitionDto> ImportDefinitionAsync(CreateUpdateFormDefinitionDto input)
        => CreateAsync(input);

    // ── Mapping helpers ─────────────────────────────────────────

    protected virtual FormDefinitionDto MapToDto(FormDefinition entity) =>
        ObjectMapper.Map<FormDefinition, FormDefinitionDto>(entity);

    protected virtual FormDefinitionListItemDto MapToListItem(FormDefinition entity)
    {
        var dto = ObjectMapper.Map<FormDefinition, FormDefinitionListItemDto>(entity);
        dto.FieldCount = entity.Fields.Count;
        return dto;
    }

    // ── Field sync ──────────────────────────────────────────────

    protected virtual void SyncFields(FormDefinition definition, List<CreateUpdateFormFieldDto> fieldDtos)
    {
        var existingIds = definition.Fields.Select(f => f.Id).ToHashSet();
        var incomingIds = fieldDtos.Where(f => f.Id.HasValue).Select(f => f.Id!.Value).ToHashSet();

        // Remove fields that are no longer present
        foreach (var id in existingIds.Except(incomingIds).ToList())
        {
            definition.RemoveField(id);
        }

        // Add or update fields
        int order = 0;
        foreach (var dto in fieldDtos)
        {
            var existing = dto.Id.HasValue ? definition.Fields.FirstOrDefault(f => f.Id == dto.Id) : null;
            if (existing != null)
            {
                existing.SetName(dto.Name)
                         .SetDisplayName(dto.DisplayName)
                         .SetDisplayNameKey(dto.DisplayNameKey)
                         .SetRequired(dto.IsRequired)
                         .SetIndexable(dto.IsIndexable)
                         .SetDisplayOrder(order++)
                         .SetOptionsJson(dto.OptionsJson);
            }
            else
            {
                var field = new FormField(
                    GuidGenerator.Create(),
                    dto.Name,
                    dto.FieldType,
                    dto.DisplayName,
                    dto.IsRequired,
                    dto.IsIndexable,
                    order++);

                field.SetDisplayNameKey(dto.DisplayNameKey)
                     .SetOptionsJson(dto.OptionsJson);

                definition.AddField(field);
                existing = field;
            }

            existing!.ReplaceBranchRules(
                (dto.BranchRules ?? new List<FormBranchRuleInput>()).Select(ToFieldRule),
                definition.TenantId);
        }
    }

    protected virtual void SyncPages(FormDefinition definition, List<CreateUpdateFormPageDto>? pageDtos)
    {
        pageDtos ??= new List<CreateUpdateFormPageDto>();
        var existingIds = definition.Pages.Select(page => page.Id).ToHashSet();
        var incomingIds = pageDtos.Where(page => page.Id.HasValue).Select(page => page.Id!.Value).ToHashSet();
        foreach (var id in existingIds.Except(incomingIds).ToList())
        {
            definition.RemovePage(id);
        }

        var order = 0;
        foreach (var dto in pageDtos)
        {
            var existing = dto.Id.HasValue ? definition.Pages.FirstOrDefault(page => page.Id == dto.Id) : null;
            if (existing != null)
            {
                existing.SetKey(dto.Key)
                    .SetDisplayName(dto.DisplayName)
                    .SetDisplayOrder(order++);
            }
            else
            {
                var page = new FormPage(GuidGenerator.Create(), dto.Key, dto.DisplayName, order++);
                definition.AddPage(page);
                existing = page;
            }

            existing.ReplaceBranchRules(
                (dto.BranchRules ?? new List<FormBranchRuleInput>()).Select(ToPageRule),
                definition.TenantId);
        }
    }

    protected virtual FormFieldBranchRule ToFieldRule(FormBranchRuleInput input)
    {
        return new FormFieldBranchRule(
            input.Id ?? GuidGenerator.Create(),
            input.SortOrder,
            input.ConditionKind,
            input.Action,
            input.TargetKey,
            input.ConditionFieldKey,
            input.ConditionValue);
    }

    protected virtual FormPageBranchRule ToPageRule(FormBranchRuleInput input)
    {
        return new FormPageBranchRule(
            input.Id ?? GuidGenerator.Create(),
            input.SortOrder,
            input.ConditionKind,
            input.Action,
            input.TargetKey,
            input.ConditionFieldKey,
            input.ConditionValue);
    }
}
