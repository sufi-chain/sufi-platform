using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Integration;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;

public sealed class TransitionScreenPreparation
{
    public IReadOnlySet<string>? Grants { get; init; }

    public IReadOnlyCollection<string>? RequiredFieldNames { get; init; }

    public string? FormKey { get; init; }
}

public class TicketTransitionScreenService : ITransientDependency
{
    private readonly IAbpLazyServiceProvider _lazyServiceProvider;

    public TicketTransitionScreenService(IAbpLazyServiceProvider lazyServiceProvider)
    {
        _lazyServiceProvider = lazyServiceProvider;
    }

    public virtual async Task<TransitionScreenPreparation> PrepareAsync(Ticket ticket, SubmitTicketTransitionInput input)
    {
        var transition = RequireTransition(ticket, input.ToStatusId);
        var grants = await GrantsAsync(transition);
        var form = await FindFormAsync(transition.FormDefinitionId);
        IReadOnlyCollection<string>? required = form == null
            ? null
            : form.Fields.Where(field => field.IsRequired && !string.IsNullOrWhiteSpace(field.Name)).Select(field => field.Name).ToList();
        return new TransitionScreenPreparation
        {
            Grants = grants,
            RequiredFieldNames = required,
            FormKey = form?.Key
        };
    }

    public virtual async Task<TicketTransitionScreenDto> DescribeAsync(Ticket ticket, Guid toStatusId)
    {
        var transition = RequireTransition(ticket, toStatusId);
        await GrantsAsync(transition);
        var form = await FindFormAsync(transition.FormDefinitionId);
        return new TicketTransitionScreenDto
        {
            ToStatusId = toStatusId,
            Name = transition.Name,
            RequireComment = transition.RequireComment,
            FormDefinitionId = transition.FormDefinitionId,
            FormName = form?.DisplayName ?? form?.Name,
            Fields = form?.Fields
                .OrderBy(field => field.DisplayOrder)
                .Select(field => new TicketTransitionFieldDto
                {
                    Name = field.Name,
                    DisplayName = string.IsNullOrWhiteSpace(field.DisplayName) ? field.Name : field.DisplayName,
                    IsRequired = field.IsRequired
                })
                .ToList() ?? []
        };
    }

    public virtual async Task SaveFormAsync(Ticket ticket, string? formKey, IReadOnlyDictionary<string, string?>? fields)
    {
        if (string.IsNullOrWhiteSpace(formKey))
        {
            return;
        }

        var records = _lazyServiceProvider.LazyGetRequiredService<IFormRecordIntegrationService>();
        var values = new Dictionary<string, object?>();
        if (fields != null)
        {
            foreach (var pair in fields)
            {
                if (!string.IsNullOrWhiteSpace(pair.Key) && !string.IsNullOrWhiteSpace(pair.Value))
                {
                    values[pair.Key] = pair.Value;
                }
            }
        }

        await records.CreateAsync(formKey, new CreateUpdateFormRecordDto
        {
            Values = values,
            SourceModule = TicketingConsts.TransitionScreenSourceModule,
            ExternalReference = ticket.Id.ToString("D")
        });
    }

    public virtual async Task<List<FormDefinitionListItemDto>> PublishedFormsAsync()
    {
        var definitions = _lazyServiceProvider.LazyGetService<IFormDefinitionIntegrationService>();
        if (definitions == null)
        {
            return [];
        }

        try
        {
            return await definitions.GetPublishedListAsync();
        }
        catch (AbpException)
        {
            return [];
        }
    }

    private static TicketWorkflowTransition RequireTransition(Ticket ticket, Guid toStatusId)
    {
        var workflow = ticket.RequireWorkflow();
        var current = ticket.RequireStatus();
        return workflow.FindTransition(current.Id, toStatusId)
            ?? throw new BusinessException(TicketingErrorCodes.InvalidStatusTransition)
                .WithData("Current", current.Key);
    }

    private async Task<IReadOnlySet<string>?> GrantsAsync(TicketWorkflowTransition transition)
    {
        if (string.IsNullOrWhiteSpace(transition.RequiredPermission))
        {
            return null;
        }

        var checker = _lazyServiceProvider.LazyGetRequiredService<IPermissionChecker>();
        if (!await checker.IsGrantedAsync(transition.RequiredPermission))
        {
            throw new BusinessException(TicketingErrorCodes.WorkflowTransitionDenied)
                .WithData("Permission", transition.RequiredPermission);
        }

        return new HashSet<string>(StringComparer.Ordinal) { transition.RequiredPermission };
    }

    private async Task<FormDefinitionDto?> FindFormAsync(Guid? formDefinitionId)
    {
        if (formDefinitionId is not Guid formId || formId == Guid.Empty)
        {
            return null;
        }

        var definitions = _lazyServiceProvider.LazyGetService<IFormDefinitionIntegrationService>();
        if (definitions == null)
        {
            throw new BusinessException(TicketingErrorCodes.TransitionScreenFormUnavailable)
                .WithData("FormDefinitionId", formId);
        }

        var listed = await definitions.GetPublishedListAsync();
        var item = listed.FirstOrDefault(form => form.Id == formId)
            ?? throw new BusinessException(TicketingErrorCodes.TransitionScreenFormUnavailable)
                .WithData("FormDefinitionId", formId);
        return await definitions.FindByKeyAsync(item.Key)
            ?? throw new BusinessException(TicketingErrorCodes.TransitionScreenFormUnavailable)
                .WithData("FormDefinitionId", formId);
    }
}
