using SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

/// <summary>
/// Loads the small catalogs JQL needs for issue types, sprints, and epic membership.
/// Parent links are read when the query names parent or epic. Ticket numbers are also read for linked-ticket queries.
/// </summary>
public static class TicketJqlPlanningScope
{
    public static async Task<TicketJqlBindContext> EnrichAsync(
        TicketJqlBindContext context,
        string? query,
        ITicketRepository tickets,
        IAbpLazyServiceProvider services,
        IAsyncQueryableExecuter executor)
    {
        var issueTypes = await IssueTypeIdsAsync(services);
        var sprints = await SprintsAsync(services);
        IReadOnlyDictionary<Guid, Guid?>? parents = null;
        IReadOnlyDictionary<string, IReadOnlyList<Guid>>? numbers = null;
        if (Mentions(query, "epic") || Mentions(query, "parent") || Mentions(query, "link"))
        {
            (parents, numbers) = await ParentsAsync(tickets, executor);
            if (!Mentions(query, "epic") && !Mentions(query, "parent"))
            {
                parents = null;
            }
        }

        IReadOnlyList<TicketJqlIssueLinkTypeName>? linkTypes = null;
        IReadOnlyList<TicketJqlIssueLinkEdge>? linkEdges = null;
        if (Mentions(query, "link"))
        {
            (linkTypes, linkEdges) = await IssueLinksAsync(services);
        }

        return new TicketJqlBindContext
        {
            CurrentUserId = context.CurrentUserId,
            UtcNow = context.UtcNow,
            StatusIdsByName = context.StatusIdsByName,
            IssueTypeIdsByName = issueTypes,
            OpenSprintIds = sprints.Open,
            ClosedSprintIds = sprints.Closed,
            SprintIdsByName = sprints.ByName,
            ParentTicketIdByTicketId = parents,
            TicketIdsByNumber = numbers,
            IssueLinkTypes = linkTypes,
            IssueLinkEdges = linkEdges
        };
    }

    public static async Task<List<string>> IssueTypeNamesAsync(IAbpLazyServiceProvider services)
    {
        var map = await IssueTypeIdsAsync(services);
        return map.Keys.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static async Task<List<string>> IssueLinkTypeNamesAsync(IAbpLazyServiceProvider services)
    {
        var (types, _) = await IssueLinksAsync(services);
        return types
            .SelectMany(type => new[] { type.Key, type.OutwardName, type.InwardName })
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static async Task<List<string>> SprintNamesAsync(IAbpLazyServiceProvider services)
    {
        var sprints = await SprintsAsync(services);
        return sprints.ByName.Keys.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static async Task<Dictionary<string, IReadOnlyList<Guid>>> IssueTypeIdsAsync(IAbpLazyServiceProvider services)
    {
        var types = await services.LazyGetRequiredService<ITicketIssueTypeRepository>().GetListAsync();
        var map = new Dictionary<string, List<Guid>>(StringComparer.OrdinalIgnoreCase);
        foreach (var type in types)
        {
            Add(map, type.Key, type.Id);
            Add(map, type.Name, type.Id);
        }

        return map.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<Guid>)pair.Value, StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<(IReadOnlyList<Guid> Open, IReadOnlyList<Guid> Closed, IReadOnlyDictionary<string, IReadOnlyList<Guid>> ByName)> SprintsAsync(
        IAbpLazyServiceProvider services)
    {
        var sprints = await services.LazyGetRequiredService<IRepository<TicketSprint, Guid>>().GetListAsync();
        var open = sprints.Where(sprint => sprint.State != TicketSprintState.Completed).Select(sprint => sprint.Id).ToList();
        var closed = sprints.Where(sprint => sprint.State == TicketSprintState.Completed).Select(sprint => sprint.Id).ToList();
        var byName = new Dictionary<string, List<Guid>>(StringComparer.OrdinalIgnoreCase);
        foreach (var sprint in sprints)
        {
            Add(byName, sprint.Name, sprint.Id);
        }

        return (
            open,
            closed,
            byName.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<Guid>)pair.Value, StringComparer.OrdinalIgnoreCase));
    }

    private static async Task<(IReadOnlyList<TicketJqlIssueLinkTypeName> Types, IReadOnlyList<TicketJqlIssueLinkEdge> Edges)> IssueLinksAsync(
        IAbpLazyServiceProvider services)
    {
        var types = await services.LazyGetRequiredService<ITicketIssueLinkTypeRepository>().GetListOrderedAsync();
        var rows = await services.LazyGetRequiredService<ITicketIssueLinkRepository>().GetListAsync();
        return (
            types.Select(type => new TicketJqlIssueLinkTypeName(type.Id, type.Key, type.OutwardName, type.InwardName, type.IsSymmetric)).ToList(),
            rows.Select(row => new TicketJqlIssueLinkEdge(row.LinkTypeId, row.SourceTicketId, row.TargetTicketId)).ToList());
    }

    private static async Task<(Dictionary<Guid, Guid?> Parents, Dictionary<string, IReadOnlyList<Guid>> Numbers)> ParentsAsync(
        ITicketRepository tickets,
        IAsyncQueryableExecuter executor)
    {
        var rows = await executor.ToListAsync(
            (await tickets.GetQueryableAsync()).Select(ticket => new { ticket.Id, ticket.Number, ticket.ParentTicketId }));
        var parents = rows.ToDictionary(row => row.Id, row => row.ParentTicketId);
        var numbers = new Dictionary<string, List<Guid>>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            Add(numbers, row.Number, row.Id);
        }

        return (
            parents,
            numbers.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<Guid>)pair.Value, StringComparer.OrdinalIgnoreCase));
    }

    private static void Add(Dictionary<string, List<Guid>> map, string? name, Guid id)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        if (!map.TryGetValue(name, out var ids))
        {
            ids = [];
            map[name] = ids;
        }

        if (!ids.Contains(id))
        {
            ids.Add(id);
        }
    }

    private static bool Mentions(string? query, string word) =>
        !string.IsNullOrEmpty(query) && query.Contains(word, StringComparison.OrdinalIgnoreCase);
}
