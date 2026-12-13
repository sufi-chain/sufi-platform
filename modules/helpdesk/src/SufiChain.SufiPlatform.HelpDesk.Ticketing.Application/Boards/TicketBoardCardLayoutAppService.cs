using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class TicketBoardCardLayoutAppService : SufiApplicationService, ITicketBoardCardLayoutAppService
{
    private readonly ITicketBoardCardLayoutRepository _layouts;
    private readonly ITicketRepository _tickets;
    private readonly IEnumerable<ITicketCardCustomFieldSource> _customFields;
    private readonly IEnumerable<ITicketBoardCardEnricher> _enrichers;

    public TicketBoardCardLayoutAppService(
        ITicketBoardCardLayoutRepository layouts,
        ITicketRepository tickets,
        IEnumerable<ITicketCardCustomFieldSource> customFields,
        IEnumerable<ITicketBoardCardEnricher> enrichers)
    {
        _layouts = layouts;
        _tickets = tickets;
        _customFields = customFields;
        _enrichers = enrichers;
    }

    [Authorize(TicketingPermissions.ManageBoards)]
    public virtual async Task<List<TicketBoardCardLayoutDto>> GetListAsync(Guid projectId)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var items = await _layouts.GetListByProjectAsync(projectId);
        var result = new List<TicketBoardCardLayoutDto>(items.Count);
        foreach (var item in items)
        {
            result.Add(await MapAsync(item, includeCustomFields: false));
        }

        return result;
    }

    [Authorize(TicketingPermissions.ManageBoards)]
    public virtual async Task<TicketBoardCardLayoutDto> GetAsync(Guid id)
    {
        var layout = await RequireAsync(id);
        return await MapAsync(layout, includeCustomFields: true);
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketBoardCardLayoutDto> GetByBoardAsync(Guid boardId)
    {
        var layout = await _layouts.FindByBoardIdAsync(boardId)
            ?? throw new BusinessException(TicketingErrorCodes.CardLayoutNotFound).WithData("BoardId", boardId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, layout.ProjectId);
        return await MapAsync(layout, includeCustomFields: false);
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketBoardCardLayoutDto> GetOrCreateAsync(GetOrCreateTicketBoardCardLayoutInput input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId);
        var existing = await _layouts.FindByBoardIdAsync(input.BoardId);
        if (existing != null)
        {
            await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, existing.ProjectId);
            return await MapAsync(existing, includeCustomFields: false);
        }

        var created = TicketBoardCardLayout.CreateDefault(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.BoardId,
            input.ProjectId,
            input.DisplayName,
            GuidGenerator.Create);
        await _layouts.InsertAsync(created, autoSave: true);
        return await MapAsync(created, includeCustomFields: false);
    }

    [Authorize(TicketingPermissions.ManageBoards)]
    public virtual async Task<TicketBoardCardLayoutDto> CreateAsync(CreateTicketBoardCardLayoutInput input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId);
        var boardId = input.BoardId == Guid.Empty ? GuidGenerator.Create() : input.BoardId;
        if (await _layouts.FindByBoardIdAsync(boardId) != null)
        {
            throw new BusinessException(TicketingErrorCodes.CardLayoutAlreadyExists).WithData("BoardId", boardId);
        }

        var created = TicketBoardCardLayout.CreateDefault(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            boardId,
            input.ProjectId,
            input.DisplayName,
            GuidGenerator.Create,
            input.Mode);
        await _layouts.InsertAsync(created, autoSave: true);
        return await MapAsync(created, includeCustomFields: true);
    }

    [Authorize(TicketingPermissions.ManageBoards)]
    public virtual async Task<TicketBoardCardLayoutDto> UpdateAsync(Guid id, UpdateTicketBoardCardLayoutInput input)
    {
        var layout = await RequireAsync(id);
        layout.Rename(input.DisplayName);
        layout.SetMode(input.Mode);
        layout.ReplaceFields(
            input.Fields.Select(field => new TicketBoardCardFieldSpec(field.FieldKey, field.Source, field.SortOrder, field.IsVisible)).ToList(),
            GuidGenerator.Create);
        await _layouts.UpdateAsync(layout, autoSave: true);
        return await MapAsync(layout, includeCustomFields: true);
    }

    [Authorize(TicketingPermissions.ManageBoards)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var layout = await RequireAsync(id);
        await _layouts.DeleteAsync(layout);
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketBoardCardsDto> GetCardsAsync(GetTicketBoardCardsInput input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId);
        var layout = await _layouts.FindByBoardIdAsync(input.BoardId);
        if (layout == null)
        {
            layout = TicketBoardCardLayout.CreateDefault(
                Guid.Empty,
                CurrentTenant.Id,
                input.BoardId,
                input.ProjectId,
                TicketBoardCardLayout.DefaultDisplayName,
                GuidGenerator.Create);
        }
        else
        {
            await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, layout.ProjectId);
        }

        var tickets = input.TicketIds.Count == 0
            ? []
            : await _tickets.GetListAsync(ticket => input.TicketIds.Contains(ticket.Id) && ticket.ProjectId == input.ProjectId);
        var customKeys = layout.Fields
            .Where(field => field.IsVisible && field.Source == TicketBoardCardFieldSource.Custom)
            .Select(field => field.FieldKey)
            .ToList();
        var custom = await ReadCustomValuesAsync(input.ProjectId, tickets.Select(ticket => ticket.Id).ToList(), customKeys);
        var cards = tickets.Select(ticket =>
        {
            custom.TryGetValue(ticket.Id, out var values);
            return TicketBoardCardMapper.FromTicket(ticket, values);
        }).ToList();
        foreach (var enricher in _enrichers)
        {
            await enricher.EnrichAsync(input.ProjectId, cards);
        }

        return new TicketBoardCardsDto
        {
            Layout = await MapAsync(layout, includeCustomFields: false),
            Cards = cards
        };
    }

    [Authorize(TicketingPermissions.ManageBoards)]
    public virtual async Task<List<TicketCardCustomFieldDefinitionDto>> GetCustomFieldDefinitionsAsync(Guid projectId)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        return await DefinitionsAsync(projectId);
    }

    protected virtual async Task<TicketBoardCardLayout> RequireAsync(Guid id)
    {
        var layout = await _layouts.FindWithFieldsAsync(id)
            ?? throw new BusinessException(TicketingErrorCodes.CardLayoutNotFound);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, layout.ProjectId);
        return layout;
    }

    protected virtual async Task<Dictionary<Guid, IReadOnlyDictionary<string, string?>>> ReadCustomValuesAsync(
        Guid projectId,
        IReadOnlyCollection<Guid> ticketIds,
        IReadOnlyCollection<string> fieldKeys)
    {
        var merged = new Dictionary<Guid, IReadOnlyDictionary<string, string?>>();
        if (ticketIds.Count == 0 || fieldKeys.Count == 0)
        {
            return merged;
        }

        foreach (var source in _customFields)
        {
            var batch = await source.GetValuesAsync(projectId, ticketIds, fieldKeys);
            foreach (var pair in batch)
            {
                if (!merged.TryGetValue(pair.Key, out var current))
                {
                    merged[pair.Key] = new Dictionary<string, string?>(pair.Value, StringComparer.Ordinal);
                    continue;
                }

                var copy = new Dictionary<string, string?>(current, StringComparer.Ordinal);
                foreach (var field in pair.Value)
                {
                    copy[field.Key] = field.Value;
                }

                merged[pair.Key] = copy;
            }
        }

        return merged;
    }

    protected virtual async Task<List<TicketCardCustomFieldDefinitionDto>> DefinitionsAsync(Guid projectId)
    {
        var list = new List<TicketCardCustomFieldDefinitionDto>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var source in _customFields)
        {
            foreach (var definition in await source.GetDefinitionsAsync(projectId))
            {
                if (string.IsNullOrWhiteSpace(definition.Key) || !seen.Add(definition.Key))
                {
                    continue;
                }

                list.Add(definition);
            }
        }

        return list;
    }

    protected virtual async Task<TicketBoardCardLayoutDto> MapAsync(TicketBoardCardLayout layout, bool includeCustomFields)
    {
        return new TicketBoardCardLayoutDto
        {
            Id = layout.Id,
            BoardId = layout.BoardId,
            ProjectId = layout.ProjectId,
            DisplayName = layout.DisplayName,
            Mode = layout.Mode,
            Fields = layout.Fields.OrderBy(field => field.SortOrder).Select(field => new TicketBoardCardFieldDto
            {
                Id = field.Id,
                FieldKey = field.FieldKey,
                Source = field.Source,
                SortOrder = field.SortOrder,
                IsVisible = field.IsVisible
            }).ToList(),
            AvailableCustomFields = includeCustomFields ? await DefinitionsAsync(layout.ProjectId) : []
        };
    }
}
