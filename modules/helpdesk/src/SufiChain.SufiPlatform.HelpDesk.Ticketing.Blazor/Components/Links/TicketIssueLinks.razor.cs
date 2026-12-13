using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Links;

public partial class TicketIssueLinks
{
    [Parameter] public Guid TicketId { get; set; }

    private ITicketIssueLinkAppService Links => LazyGetRequiredService(ref _linkService);
    private ITicketIssueLinkAppService? _linkService;

    private List<TicketIssueLinkDto> _items = [];
    private List<TicketIssueLinkTypeDto> _types = [];
    private List<TicketIssueLinkCandidateDto> _candidates = [];
    private string _selectedType = string.Empty;
    private string _query = string.Empty;
    private string _typeKey = string.Empty;
    private string _outwardName = string.Empty;
    private string _inwardName = string.Empty;
    private bool _symmetric;
    private bool _searched;
    private Guid _loadedTicket;

    protected override async Task OnParametersSetAsync()
    {
        if (TicketId == Guid.Empty || TicketId == _loadedTicket)
        {
            return;
        }

        _loadedTicket = TicketId;
        await ExecuteWithLoadingAsync(ReloadAsync, "issue-links");
    }

    private async Task ReloadAsync()
    {
        _types = await Links.GetTypesAsync();
        _items = await Links.GetListAsync(TicketId);
    }

    private async Task SearchAsync()
    {
        _searched = true;
        _candidates = await Links.SearchAsync(new SearchTicketIssueLinksInput
        {
            TicketId = TicketId,
            Query = _query
        });
    }

    private async Task AddAsync(Guid otherTicketId)
    {
        if (!TryParseSelection(_selectedType, out var typeId, out var direction))
        {
            return;
        }

        _items = await Links.AddAsync(new AddTicketIssueLinkInput
        {
            TicketId = TicketId,
            OtherTicketId = otherTicketId,
            LinkTypeId = typeId,
            Direction = direction
        });
        _candidates.RemoveAll(candidate => candidate.Id == otherTicketId);
    }

    private async Task RemoveAsync(Guid linkId)
    {
        _items = await Links.RemoveAsync(linkId);
    }

    private async Task CreateTypeAsync()
    {
        if (string.IsNullOrWhiteSpace(_typeKey) || string.IsNullOrWhiteSpace(_outwardName) || string.IsNullOrWhiteSpace(_inwardName))
        {
            return;
        }

        await Links.CreateTypeAsync(new CreateTicketIssueLinkTypeInput
        {
            Key = _typeKey,
            OutwardName = _outwardName,
            InwardName = _inwardName,
            IsSymmetric = _symmetric
        });
        _typeKey = string.Empty;
        _outwardName = string.Empty;
        _inwardName = string.Empty;
        _symmetric = false;
        _types = await Links.GetTypesAsync();
    }

    private async Task DeleteTypeAsync(Guid id)
    {
        await Links.DeleteTypeAsync(id);
        _types = await Links.GetTypesAsync();
    }

    private IEnumerable<(string Value, string Label)> TypeOptions()
    {
        foreach (var type in _types)
        {
            yield return (type.Id.ToString("N") + ":0", RelationName(type, TicketIssueLinkDirection.Outward));
            if (!type.IsSymmetric)
            {
                yield return (type.Id.ToString("N") + ":1", RelationName(type, TicketIssueLinkDirection.Inward));
            }
        }
    }

    private string RelationLabel(TicketIssueLinkDto link) =>
        RelationName(link.LinkTypeKey, link.Direction == TicketIssueLinkDirection.Inward ? link.InwardName : link.OutwardName, link.Direction);

    private string RelationName(TicketIssueLinkTypeDto type, TicketIssueLinkDirection direction) =>
        RelationName(type.Key, direction == TicketIssueLinkDirection.Inward ? type.InwardName : type.OutwardName, direction);

    private string RelationName(string key, string fallback, TicketIssueLinkDirection direction)
    {
        var suffix = direction == TicketIssueLinkDirection.Inward ? "Inward" : "Outward";
        var localized = L["Ticketing:LinkType:" + key + ":" + suffix];
        return localized.ResourceNotFound ? fallback : localized.Value;
    }

    private static bool TryParseSelection(string? value, out Guid typeId, out TicketIssueLinkDirection direction)
    {
        typeId = Guid.Empty;
        direction = TicketIssueLinkDirection.Outward;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var parts = value.Split(':');
        if (parts.Length != 2 || !Guid.TryParse(parts[0], out typeId))
        {
            return false;
        }

        direction = parts[1] == "1" ? TicketIssueLinkDirection.Inward : TicketIssueLinkDirection.Outward;
        return typeId != Guid.Empty;
    }
}
