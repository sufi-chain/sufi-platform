using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiForms.Mcp;

/// <summary>
/// MCP tools for AI agents to interact with SufiForms.
/// All tools are permission-scoped and only operate on indexable fields for queries.
/// Large exports must enqueue a <c>FormDataJob</c> instead of streaming synchronously.
/// </summary>
[Authorize]
public class FormsMcpAppService : SufiApplicationService
{
    protected IFormDefinitionRepository DefinitionRepository { get; }
    protected IFormRecordAppService RecordAppService { get; }
    protected FormRecordLookupDisplayResolver LookupDisplayResolver { get; }

    public FormsMcpAppService(
        IFormDefinitionRepository definitionRepository,
        IFormRecordAppService recordAppService,
        FormRecordLookupDisplayResolver lookupDisplayResolver)
    {
        DefinitionRepository = definitionRepository;
        RecordAppService = recordAppService;
        LookupDisplayResolver = lookupDisplayResolver;
        LocalizationResource = typeof(Localization.SufiFormsResource);
    }

    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.ListForms,
        "Returns all published, active form definitions visible to the current tenant. "
        + "Use this to discover which forms are available before querying records.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(SufiFormsPermissions.Records.Default)]
    public virtual async Task<List<FormDefinitionListItemDto>> ListFormsAsync()
    {
        var definitions = await DefinitionRepository.GetPublishedAsync(includeDetails: false);
        return ObjectMapper.Map<List<FormDefinition>, List<FormDefinitionListItemDto>>(definitions);
    }

    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.DescribeForm,
        "Returns the complete field schema of a published form, including field types, "
        + "indexable flags, and required flags. Use this before querying or submitting records "
        + "so you know which fields are available and which support filtering.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(SufiFormsPermissions.Records.Default)]
    public virtual async Task<FormDefinitionDto> DescribeFormAsync(string formKey)
    {
        var definition = await DefinitionRepository.GetByKeyAsync(formKey, includeDetails: true);
        if (!definition.IsActive || definition.PublishState != FormPublishState.Published)
        {
            throw new BusinessException(definition.PublishState == FormPublishState.Archived
                    ? SufiFormsErrorCodes.FormDefinitionArchived
                    : SufiFormsErrorCodes.FormDefinitionNotPublished)
                .WithData("formKey", formKey);
        }

        return ObjectMapper.Map<FormDefinition, FormDefinitionDto>(definition);
    }

    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.QueryRecords,
        "Queries form records using the schema-driven Query DSL. "
        + "Use LookupDisplayValues display names in replies instead of organization unit IDs; "
        + "a null display name means unavailable, so do not invent one. Keep Values IDs for filters and writes. "
        + "Filters and sorting are restricted to indexable fields only. "
        + "For large result sets, enqueue an export job via forms.enqueue_export instead.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(SufiFormsPermissions.Records.Default)]
    public virtual async Task<PagedResultDto<FormRecordDto>> QueryRecordsAsync(
        string formKey,
        FormQueryInput input)
    {
        var result = await RecordAppService.QueryAsync(formKey, input);
        await LookupDisplayResolver.ResolveAsync(result.Items);
        return result;
    }

    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.GetRecord,
        "Returns a single form record by its id, including all field values. "
        + "Use LookupDisplayValues display names in replies; keep Values IDs for writes. "
        + "A null display name means unavailable, not a name to infer.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(SufiFormsPermissions.Records.Default)]
    public virtual async Task<FormRecordDto> GetRecordAsync(Guid id)
    {
        var result = await RecordAppService.GetAsync(id);
        await LookupDisplayResolver.ResolveAsync(new[] { result });
        return result;
    }

    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.CreateRecord,
        "Creates a new form record. Values must conform to the form's published field schema. "
        + "Use forms.describe_form first to learn the field names and types. "
        + "Required fields must be present; layout-only fields (Section, Divider, …) are skipped.", Effect = AgentActionEffect.Write)]
    [Authorize(SufiFormsPermissions.Records.Create)]
    public virtual async Task<FormRecordDto> CreateRecordAsync(
        string formKey,
        CreateUpdateFormRecordDto input)
    {
        var result = await RecordAppService.CreateAsync(formKey, input);
        await LookupDisplayResolver.ResolveAsync(new[] { result });
        return result;
    }

    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.UpdateRecord,
        "Updates the values of an existing form record. The record must belong to a published form. "
        + "Provide the full values dictionary — any omitted field will be treated as cleared.", Effect = AgentActionEffect.Write)]
    [Authorize(SufiFormsPermissions.Records.Edit)]
    public virtual async Task<FormRecordDto> UpdateRecordAsync(
        Guid id,
        CreateUpdateFormRecordDto input)
    {
        var result = await RecordAppService.UpdateAsync(id, input);
        await LookupDisplayResolver.ResolveAsync(new[] { result });
        return result;
    }
}
