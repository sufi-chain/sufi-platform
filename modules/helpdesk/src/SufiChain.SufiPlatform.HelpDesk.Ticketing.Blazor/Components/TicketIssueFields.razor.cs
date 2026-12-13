using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components;

public partial class TicketIssueFields
{
    [Parameter] public Guid ProjectId { get; set; }

    [Parameter] public string IssueTypeId { get; set; } = string.Empty;

    [Parameter] public EventCallback<string> IssueTypeIdChanged { get; set; }

    [Parameter] public string ParentTicketId { get; set; } = string.Empty;

    [Parameter] public EventCallback<string> ParentTicketIdChanged { get; set; }

    [Parameter] public List<TicketCustomFieldValueDto> Fields { get; set; } = [];

    [Parameter] public EventCallback<List<TicketCustomFieldValueDto>> FieldsChanged { get; set; }

    [Parameter] public Guid? ExcludeTicketId { get; set; }

    private ITicketIssueTypeAppService TypesService => LazyGetRequiredService(ref _typesService);
    private ITicketIssueTypeAppService? _typesService;

    private ITicketAppService TicketsService => LazyGetRequiredService(ref _ticketsService);
    private ITicketAppService? _ticketsService;

    private List<TicketIssueTypeDto> _types = [];
    private List<TicketIssueTypeDto> _parentTypes = [];
    private List<TicketListDto> _parents = [];
    private Guid _loadedProject;
    private string _loadedType = "\0";

    private bool HasProject => ProjectId != Guid.Empty;

    protected override async Task OnParametersSetAsync()
    {
        if (ProjectId != _loadedProject)
        {
            _loadedProject = ProjectId;
            await LoadTypesAsync();
        }

        if (!string.Equals(IssueTypeId, _loadedType, StringComparison.Ordinal))
        {
            _loadedType = IssueTypeId;
            await ReloadAsync(preserveValues: true);
        }
    }

    private async Task OnTypeChanged(string? value)
    {
        var next = value ?? string.Empty;
        _loadedType = next;
        await IssueTypeIdChanged.InvokeAsync(next);
        await ParentTicketIdChanged.InvokeAsync(string.Empty);
        await ReloadAsync(preserveValues: false);
    }

    private Task OnParentChanged(string? value) => ParentTicketIdChanged.InvokeAsync(value ?? string.Empty);

    private async Task LoadTypesAsync()
    {
        _types = [];
        if (!HasProject)
        {
            return;
        }

        _types = await TypesService.GetListByProjectAsync(ProjectId) ?? [];
    }

    private async Task ReloadAsync(bool preserveValues)
    {
        _parentTypes = [];
        _parents = [];
        if (!Guid.TryParse(IssueTypeId, out var typeId))
        {
            if (!preserveValues && Fields.Count > 0)
            {
                await FieldsChanged.InvokeAsync([]);
            }

            return;
        }

        var selected = _types.FirstOrDefault(type => type.Id == typeId);
        if (selected != null && selected.Level != TicketIssueTypeLevel.Epic)
        {
            var parentLevel = (TicketIssueTypeLevel)((int)selected.Level - 1);
            _parentTypes = _types.Where(type => type.Level == parentLevel && type.IsActive).ToList();
            var parents = new List<TicketListDto>();
            foreach (var parentType in _parentTypes)
            {
                var page = await TicketsService.GetListAsync(new GetTicketsInput
                {
                    ProjectId = ProjectId,
                    IssueTypeId = parentType.Id,
                    MaxResultCount = 50
                });
                parents.AddRange(page.Items.Where(item => item.Id != ExcludeTicketId));
            }

            _parents = parents;
        }

        var schema = await TypesService.GetCustomFieldSchemaAsync(typeId) ?? [];
        if (preserveValues)
        {
            foreach (var field in schema)
            {
                var current = Fields.FirstOrDefault(item => item.FieldKey == field.FieldKey);
                if (current != null)
                {
                    field.Value = current.Value;
                }
            }
        }

        await FieldsChanged.InvokeAsync(schema);
    }
}
