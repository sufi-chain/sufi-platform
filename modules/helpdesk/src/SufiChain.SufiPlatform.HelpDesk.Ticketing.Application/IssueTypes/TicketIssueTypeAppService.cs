using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.SufiForms.Integration;
using Volo.Abp;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class TicketIssueTypeAppService : SufiApplicationService, ITicketIssueTypeAppService
{
    private readonly ITicketIssueTypeRepository _types;
    private readonly ITicketRepository _tickets;
    private readonly ITicketWorkflowRepository _workflows;
    private readonly TicketIssueTypeDefaults _defaults;
    private readonly IFormDefinitionIntegrationService _forms;

    public TicketIssueTypeAppService(
        ITicketIssueTypeRepository types,
        ITicketRepository tickets,
        ITicketWorkflowRepository workflows,
        TicketIssueTypeDefaults defaults,
        IFormDefinitionIntegrationService forms)
    {
        _types = types;
        _tickets = tickets;
        _workflows = workflows;
        _defaults = defaults;
        _forms = forms;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<TicketIssueTypeDto>> GetListByProjectAsync(Guid projectId)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        await _defaults.EnsureAsync(projectId);
        var items = await _types.GetListByProjectAsync(projectId);
        return items.Select(Map).ToList();
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketIssueTypeDto> GetAsync(Guid id)
    {
        var type = await _types.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, type.ProjectId);
        return Map(type);
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<TicketCustomFieldValueDto>> GetCustomFieldSchemaAsync(Guid id)
    {
        var type = await GetAsync(id);
        if (string.IsNullOrWhiteSpace(type.CustomFieldFormKey))
        {
            return [];
        }

        var definition = await _forms.FindByKeyAsync(type.CustomFieldFormKey);
        if (definition == null)
        {
            return [];
        }

        return definition.Fields
            .OrderBy(field => field.DisplayOrder)
            .Select(field => new TicketCustomFieldValueDto
            {
                FieldKey = field.Name,
                Label = string.IsNullOrWhiteSpace(field.DisplayName) ? field.Name : field.DisplayName,
                Kind = TicketCustomFieldKinds.From(field.FieldType)
            })
            .ToList();
    }

    [Authorize(TicketingPermissions.ManageIssueTypes)]
    public virtual async Task<List<TicketIssueTypeFormOptionDto>> GetPublishedFormsAsync()
    {
        var forms = await _forms.GetPublishedListAsync();
        return forms.Select(form => new TicketIssueTypeFormOptionDto
        {
            Id = form.Id,
            Key = form.Key,
            DisplayName = string.IsNullOrWhiteSpace(form.DisplayName) ? form.Name : form.DisplayName
        }).ToList();
    }

    [Authorize(TicketingPermissions.ManageIssueTypes)]
    public virtual async Task<TicketIssueTypeDto> CreateAsync(SaveTicketIssueTypeInput input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId);
        var key = TicketIssueType.NormalizeKey(input.Key);
        if (await _types.FindByProjectKeyAsync(input.ProjectId, key) != null)
        {
            throw new BusinessException(TicketingErrorCodes.IssueTypeKeyDuplicate).WithData("Key", key);
        }

        await EnsureWorkflowAsync(input.DefaultWorkflowId, input.ProjectId);
        var type = new TicketIssueType(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.ProjectId,
            key,
            input.Name,
            input.Level,
            input.SortOrder,
            input.Icon,
            input.Color);
        Apply(type, input);
        await _types.InsertAsync(type, autoSave: true);
        return Map(type);
    }

    [Authorize(TicketingPermissions.ManageIssueTypes)]
    public virtual async Task<TicketIssueTypeDto> UpdateAsync(Guid id, SaveTicketIssueTypeInput input)
    {
        var type = await _types.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, type.ProjectId);
        if (input.ProjectId != type.ProjectId)
        {
            throw new BusinessException(TicketingErrorCodes.IssueParentProject);
        }

        var key = TicketIssueType.NormalizeKey(input.Key);
        var duplicate = await _types.FindByProjectKeyAsync(type.ProjectId, key);
        if (duplicate != null && duplicate.Id != type.Id)
        {
            throw new BusinessException(TicketingErrorCodes.IssueTypeKeyDuplicate).WithData("Key", key);
        }

        await EnsureWorkflowAsync(input.DefaultWorkflowId, type.ProjectId);
        type.SetKey(key);
        type.Rename(input.Name);
        Apply(type, input);
        await _types.UpdateAsync(type, autoSave: true);
        return Map(type);
    }

    [Authorize(TicketingPermissions.ManageIssueTypes)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var type = await _types.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, type.ProjectId);
        var used = await _tickets.GetCountByQueueAsync(issueTypeId: id);
        if (used > 0)
        {
            throw new BusinessException(TicketingErrorCodes.IssueTypeInUse).WithData("Count", used);
        }

        await _types.DeleteAsync(type);
    }

    private async Task EnsureWorkflowAsync(Guid? workflowId, Guid projectId)
    {
        if (!workflowId.HasValue)
        {
            return;
        }

        var workflow = await _workflows.GetAsync(workflowId.Value);
        if (workflow.ProjectId.HasValue && workflow.ProjectId != projectId)
        {
            throw new BusinessException(TicketingErrorCodes.IssueParentProject);
        }
    }

    private static void Apply(TicketIssueType type, SaveTicketIssueTypeInput input)
    {
        type.SetDescription(input.Description);
        type.SetIcon(input.Icon);
        type.SetColor(input.Color);
        type.SetLevel(input.Level);
        type.SetSortOrder(input.SortOrder);
        type.SetActive(input.IsActive);
        type.SetDefaultWorkflow(input.DefaultWorkflowId);
        type.SetCustomFieldForm(input.CustomFieldFormDefinitionId, input.CustomFieldFormKey);
    }

    private static TicketIssueTypeDto Map(TicketIssueType type) => new()
    {
        Id = type.Id,
        ProjectId = type.ProjectId,
        Key = type.Key,
        Name = type.Name,
        Description = type.Description,
        Icon = type.Icon,
        Color = type.Color,
        DefaultWorkflowId = type.DefaultWorkflowId,
        CustomFieldFormDefinitionId = type.CustomFieldFormDefinitionId,
        CustomFieldFormKey = type.CustomFieldFormKey,
        Level = type.Level,
        SortOrder = type.SortOrder,
        IsActive = type.IsActive
    };
}
