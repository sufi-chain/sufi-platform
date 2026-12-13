using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class TicketWorkflowAppService : SufiApplicationService, ITicketWorkflowAppService
{
    private readonly ITicketWorkflowRepository _workflows;
    private readonly ITicketRepository _tickets;

    public TicketWorkflowAppService(ITicketWorkflowRepository workflows, ITicketRepository tickets)
    {
        _workflows = workflows;
        _tickets = tickets;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<TicketWorkflowDto>> GetListAsync()
    {
        var items = await _workflows.GetListWithDetailsAsync();
        items = (await HelpDeskProjectAccessLookup.WhereConfiguredAsync(LazyServiceProvider, items, workflow => workflow.ProjectId)).ToList();
        return items.Select(Map).ToList();
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketWorkflowDto> GetAsync(Guid id)
    {
        var workflow = await _workflows.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, workflow.ProjectId, allowUnscoped: workflow.ProjectId == null);
        return Map(workflow);
    }

    public virtual async Task<List<TicketWorkflowStatusOptionDto>> GetStatusOptionsAsync()
    {
        var checker = LazyServiceProvider.LazyGetRequiredService<IPermissionChecker>();
        var staff = await checker.IsGrantedAsync(TicketingPermissions.Tickets.Default);
        if (!staff && !await checker.IsGrantedAsync(TicketingPermissions.Tickets.My))
        {
            throw new AbpAuthorizationException(TicketingPermissions.Tickets.My);
        }

        var items = await GetListAsync();
        if (!staff)
        {
            items = items.Select(workflow =>
            {
                workflow.Statuses = workflow.Statuses.Where(status => status.ShowOnPortal).ToList();
                return workflow;
            }).ToList();
        }
        return items
            .SelectMany(workflow => workflow.Statuses.Select(status => new TicketWorkflowStatusOptionDto
            {
                Id = status.Id,
                Name = status.Name,
                Color = status.Color,
                WorkflowId = workflow.Id,
                WorkflowName = workflow.Name,
                ShowOnPortal = status.ShowOnPortal
            }))
            .ToList();
    }

    [Authorize(TicketingPermissions.ManageWorkflows)]
    public virtual async Task<TicketWorkflowDto> CreateAsync(SaveTicketWorkflowInput input)
    {
        await EnsureManageAsync();
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: input.ProjectId == null);
        var workflow = new TicketWorkflow(GuidGenerator.Create(), CurrentTenant.Id, input.Name, input.ProjectId, input.IsDefault);
        await ClearOtherDefaultsAsync(workflow);
        await _workflows.InsertAsync(workflow, autoSave: true);
        return Map(workflow);
    }

    [Authorize(TicketingPermissions.ManageWorkflows)]
    public virtual async Task<TicketWorkflowDto> UpdateAsync(Guid id, SaveTicketWorkflowInput input)
    {
        await EnsureManageAsync();
        var workflow = await _workflows.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, workflow.ProjectId, allowUnscoped: workflow.ProjectId == null);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, allowUnscoped: input.ProjectId == null);
        workflow.Rename(input.Name);
        workflow.AssignProject(input.ProjectId);
        workflow.SetDefault(input.IsDefault);
        await ClearOtherDefaultsAsync(workflow);
        await _workflows.UpdateAsync(workflow, autoSave: true);
        return Map(workflow);
    }

    [Authorize(TicketingPermissions.ManageWorkflows)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await EnsureManageAsync();
        var workflow = await _workflows.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, workflow.ProjectId, allowUnscoped: workflow.ProjectId == null);
        foreach (var status in workflow.Statuses)
        {
            var count = await _workflows.CountTicketsInStatusAsync(status.Id);
            if (count > 0)
            {
                throw new BusinessException(TicketingErrorCodes.WorkflowStatusInUse).WithData("0", count);
            }
        }

        await _workflows.DeleteAsync(workflow);
    }

    [Authorize(TicketingPermissions.ManageWorkflows)]
    public virtual async Task<TicketWorkflowDto> AddStatusAsync(Guid workflowId, SaveTicketWorkflowStatusInput input)
    {
        await EnsureManageAsync();
        var workflow = await RequireWorkflowAsync(workflowId);
        var key = string.IsNullOrWhiteSpace(input.Key) ? GuidGenerator.Create().ToString("N") : input.Key.Trim();
        var status = new TicketWorkflowStatus(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            workflow.Id,
            key,
            input.SortOrder,
            input.Color,
            input.IsInitial,
            input.IsFinal,
            input.IsCancelled,
            input.PausesSla,
            input.StopsSla,
            input.ShowOnPortal,
            nameLocalizationKey: null,
            input.Category);
        ApplyTexts(status, input);
        workflow.AddStatus(status);
        await _workflows.UpdateAsync(workflow, autoSave: true);
        return Map(workflow);
    }

    [Authorize(TicketingPermissions.ManageWorkflows)]
    public virtual async Task<TicketWorkflowDto> UpdateStatusAsync(Guid workflowId, Guid statusId, SaveTicketWorkflowStatusInput input)
    {
        await EnsureManageAsync();
        var workflow = await RequireWorkflowAsync(workflowId);
        var status = workflow.GetStatus(statusId);
        status.Recolor(input.Color);
        status.Reorder(input.SortOrder);
        status.SetFlags(input.IsInitial, input.IsFinal, input.IsCancelled, input.PausesSla, input.StopsSla, input.ShowOnPortal);
        status.SetCategory(input.Category);
        if (input.IsInitial)
        {
            foreach (var other in workflow.Statuses.Where(item => item.Id != status.Id))
            {
                other.ClearInitial();
            }
        }

        ApplyTexts(status, input);
        await _workflows.UpdateAsync(workflow, autoSave: true);
        return Map(workflow);
    }

    [Authorize(TicketingPermissions.ManageWorkflows)]
    public virtual async Task<TicketWorkflowDto> DeleteStatusAsync(Guid workflowId, Guid statusId, MoveTicketsFromStatusInput? move = null)
    {
        await EnsureManageAsync();
        var workflow = await RequireWorkflowAsync(workflowId);
        var count = await _workflows.CountTicketsInStatusAsync(statusId);
        if (count > 0)
        {
            if (move == null || move.ToStatusId == Guid.Empty || move.ToStatusId == statusId)
            {
                throw new BusinessException(TicketingErrorCodes.WorkflowStatusInUse).WithData("0", count);
            }

            var target = workflow.GetStatus(move.ToStatusId);
            var tickets = await _tickets.GetListAsync(ticket => ticket.WorkflowStatusId == statusId);
            foreach (var ticket in tickets)
            {
                ticket.Bind(workflow);
                ticket.AdminMoveTo(target, Clock.Now, CurrentUser.Id);
                await _tickets.UpdateAsync(ticket);
            }
        }

        workflow.RemoveStatus(statusId);
        await _workflows.UpdateAsync(workflow, autoSave: true);
        return Map(workflow);
    }

    [Authorize(TicketingPermissions.ManageWorkflows)]
    public virtual async Task<TicketWorkflowDto> AddTransitionAsync(Guid workflowId, SaveTicketWorkflowTransitionInput input)
    {
        await EnsureManageAsync();
        var workflow = await RequireWorkflowAsync(workflowId);
        workflow.GetStatus(input.ToStatusId);
        if (input.FromStatusId.HasValue)
        {
            workflow.GetStatus(input.FromStatusId.Value);
        }

        var transition = new TicketWorkflowTransition(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            workflow.Id,
            input.FromStatusId,
            input.ToStatusId,
            input.Name,
            input.RequiredPermission);
        transition.SetScreen(input.FormDefinitionId, input.RequireComment);
        workflow.AddTransition(transition);
        await _workflows.UpdateAsync(workflow, autoSave: true);
        return Map(workflow);
    }

    [Authorize(TicketingPermissions.ManageWorkflows)]
    public virtual async Task<TicketWorkflowDto> UpdateTransitionScreenAsync(Guid workflowId, Guid transitionId, SaveTicketWorkflowTransitionInput input)
    {
        await EnsureManageAsync();
        var workflow = await RequireWorkflowAsync(workflowId);
        var transition = workflow.Transitions.FirstOrDefault(item => item.Id == transitionId)
            ?? throw new BusinessException(TicketingErrorCodes.WorkflowTransitionNotFound);
        transition.SetScreen(input.FormDefinitionId, input.RequireComment);
        await _workflows.UpdateAsync(workflow, autoSave: true);
        return Map(workflow);
    }

    [Authorize(TicketingPermissions.ManageWorkflows)]
    public virtual async Task<List<TicketTransitionFormOptionDto>> GetPublishedFormsAsync()
    {
        var forms = await LazyServiceProvider.LazyGetRequiredService<TicketTransitionScreenService>().PublishedFormsAsync();
        return forms.Select(form => new TicketTransitionFormOptionDto
        {
            Id = form.Id,
            DisplayName = form.DisplayName
        }).ToList();
    }

    [Authorize(TicketingPermissions.ManageWorkflows)]
    public virtual async Task<TicketWorkflowDto> DeleteTransitionAsync(Guid workflowId, Guid transitionId)
    {
        await EnsureManageAsync();
        var workflow = await RequireWorkflowAsync(workflowId);
        workflow.RemoveTransition(transitionId);
        await _workflows.UpdateAsync(workflow, autoSave: true);
        return Map(workflow);
    }

    [Authorize(TicketingPermissions.ManageWorkflows)]
    public virtual async Task<TicketWorkflowDto> CopyToProjectAsync(Guid workflowId, CopyTicketWorkflowToProjectInput input)
    {
        await EnsureManageAsync();
        if (input.ProjectId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.VersionProjectRequired);
        }

        var source = await RequireWorkflowAsync(workflowId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId);
        var existing = await _workflows.FindDefaultForProjectAsync(input.ProjectId);
        var copy = TicketWorkflowProjectSeeder.CopyForProject(
            source,
            CurrentTenant.Id,
            input.ProjectId,
            GuidGenerator.Create,
            isDefault: existing == null);
        await _workflows.InsertAsync(copy, autoSave: true);
        return Map(copy);
    }

    protected virtual async Task EnsureManageAsync()
    {
        var checker = LazyServiceProvider.LazyGetRequiredService<IPermissionChecker>();
        if (!await checker.IsGrantedAsync(TicketingPermissions.ManageWorkflows))
        {
            throw new AbpAuthorizationException(TicketingPermissions.ManageWorkflows);
        }
    }

    protected virtual async Task<TicketWorkflow> RequireWorkflowAsync(Guid id)
    {
        var workflow = await _workflows.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, workflow.ProjectId, allowUnscoped: workflow.ProjectId == null);
        return workflow;
    }

    protected virtual async Task ClearOtherDefaultsAsync(TicketWorkflow workflow)
    {
        if (!workflow.IsDefault)
        {
            return;
        }

        var others = await _workflows.GetListAsync();
        foreach (var other in others.Where(item => item.Id != workflow.Id && item.ProjectId == workflow.ProjectId && item.IsDefault))
        {
            other.SetDefault(false);
            await _workflows.UpdateAsync(other);
        }
    }

    protected virtual void ApplyTexts(TicketWorkflowStatus status, SaveTicketWorkflowStatusInput input)
    {
        var name = new TicketWorkflowLocalizedText();
        name.SetText("fa", input.NameFa);
        name.SetText("en", string.IsNullOrWhiteSpace(input.NameEn) ? input.Name : input.NameEn);
        name.SetText("ar", input.NameAr);
        name.SetText("es", input.NameEs);
        var portal = new TicketWorkflowLocalizedText();
        portal.SetText("fa", input.PortalFa);
        portal.SetText("en", input.PortalEn);
        portal.SetText("ar", input.PortalAr);
        portal.SetText("es", input.PortalEs);
        status.Rename(name, portal);
    }

    protected virtual TicketWorkflowDto Map(TicketWorkflow workflow)
    {
        var culture = CultureInfo.CurrentUICulture.Name;
        return new TicketWorkflowDto
        {
            Id = workflow.Id,
            Name = workflow.Name,
            ProjectId = workflow.ProjectId,
            IsDefault = workflow.IsDefault,
            TemplateKind = workflow.TemplateKind,
            Statuses = workflow.Statuses.OrderBy(status => status.SortOrder).Select(status => new TicketWorkflowStatusDto
            {
                Id = status.Id,
                Key = status.Key,
                Name = status.Name.Resolve(culture, "en", key => L[key]),
                NameFa = status.Name.Fa,
                NameEn = status.Name.En,
                NameAr = status.Name.Ar,
                NameEs = status.Name.Es,
                Color = status.Color,
                SortOrder = status.SortOrder,
                IsInitial = status.IsInitial,
                IsFinal = status.IsFinal,
                IsCancelled = status.IsCancelled,
                PausesSla = status.PausesSla,
                StopsSla = status.StopsSla,
                ShowOnPortal = status.ShowOnPortal,
                Category = status.Category,
                PortalLabel = status.PortalLabel.Resolve(culture, "en", key => L[key]),
                PortalFa = status.PortalLabel.Fa,
                PortalEn = status.PortalLabel.En,
                PortalAr = status.PortalLabel.Ar,
                PortalEs = status.PortalLabel.Es
            }).ToList(),
            Transitions = workflow.Transitions.Select(transition => new TicketWorkflowTransitionDto
            {
                Id = transition.Id,
                FromStatusId = transition.FromStatusId,
                ToStatusId = transition.ToStatusId,
                Name = transition.Name,
                RequiredPermission = transition.RequiredPermission,
                FormDefinitionId = transition.FormDefinitionId,
                RequireComment = transition.RequireComment
            }).ToList()
        };
    }
}
