using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.Tags.Caching;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;

public class TicketLabelEditor : ITransientDependency
{
    private readonly ITagRepository _tags;
    private readonly ITagLinkRepository _links;
    private readonly ITicketRepository _tickets;
    private readonly TagManager _tagManager;
    private readonly IGuidGenerator _guids;
    private readonly ICurrentTenant _tenant;
    private readonly IAbpLazyServiceProvider _lazyServiceProvider;

    public TicketLabelEditor(
        ITagRepository tags,
        ITagLinkRepository links,
        ITicketRepository tickets,
        TagManager tagManager,
        IGuidGenerator guids,
        ICurrentTenant tenant,
        IAbpLazyServiceProvider lazyServiceProvider)
    {
        _tags = tags;
        _links = links;
        _tickets = tickets;
        _tagManager = tagManager;
        _guids = guids;
        _tenant = tenant;
        _lazyServiceProvider = lazyServiceProvider;
    }

    public virtual async Task AddAsync(Guid ticketId, string name)
    {
        var tag = await FindOrCreateAsync(name);
        if (await _links.ExistsAsync(tag.Id, TicketingConsts.TicketLabelEntityType, ticketId, _tenant.Id))
        {
            return;
        }

        await _links.InsertAsync(
            new TagLink(_guids.Create(), tag.Id, TicketingConsts.TicketLabelEntityType, ticketId, _tenant.Id),
            autoSave: true);
        await SyncLabelNamesAsync(ticketId);
        await ClearCacheAsync(ticketId);
    }

    public virtual async Task<List<Tag>> GetTagsAsync(Guid ticketId)
    {
        var links = await _links.GetListByEntityAsync(TicketingConsts.TicketLabelEntityType, ticketId, _tenant.Id);
        if (links.Count == 0)
        {
            return [];
        }

        var ids = links.Select(link => link.TagId).Distinct().ToList();
        var tags = await _tags.GetListAsync(tag => ids.Contains(tag.Id));
        return tags
            .Where(tag => string.Equals(tag.Scope, TicketingConsts.TicketLabelScope, StringComparison.Ordinal))
            .OrderBy(tag => tag.Name, StringComparer.CurrentCulture)
            .ToList();
    }

    public virtual async Task<List<string>> GetNamesAsync(Guid ticketId) =>
        (await GetTagsAsync(ticketId)).Select(tag => tag.Name).ToList();

    public virtual async Task SetNamesAsync(Guid ticketId, IEnumerable<string> names)
    {
        var wanted = names
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var current = await GetNamesAsync(ticketId);
        foreach (var name in wanted.Where(name => current.All(existing => !string.Equals(existing, name, StringComparison.CurrentCultureIgnoreCase))))
        {
            await AddAsync(ticketId, name);
        }

        foreach (var name in current.Where(name => wanted.All(next => !string.Equals(next, name, StringComparison.CurrentCultureIgnoreCase))))
        {
            await RemoveAsync(ticketId, name);
        }
    }

    public virtual async Task RemoveAsync(Guid ticketId, string name)
    {
        var tag = await _tags.FindByNameAsync(TicketingConsts.TicketLabelScope, Normalize(name), _tenant.Id);
        if (tag == null)
        {
            return;
        }

        var links = await _links.GetListByEntityAsync(TicketingConsts.TicketLabelEntityType, ticketId, _tenant.Id);
        var target = links.FirstOrDefault(link => link.TagId == tag.Id);
        if (target == null)
        {
            return;
        }

        await _links.DeleteAsync(target, autoSave: true);
        await SyncLabelNamesAsync(ticketId);
        await ClearCacheAsync(ticketId);
    }

    private async Task SyncLabelNamesAsync(Guid ticketId)
    {
        var ticket = await _tickets.FindAsync(ticketId);
        if (ticket == null)
        {
            return;
        }

        var links = await _links.GetListByEntityAsync(TicketingConsts.TicketLabelEntityType, ticketId, _tenant.Id);
        if (links.Count == 0)
        {
            ticket.SetLabelNames(null);
            await _tickets.UpdateAsync(ticket, autoSave: true);
            return;
        }

        var ids = links.Select(link => link.TagId).Distinct().ToList();
        var tags = await _tags.GetListAsync(tag => ids.Contains(tag.Id));
        ticket.SetLabelNames(tags
            .Where(tag => string.Equals(tag.Scope, TicketingConsts.TicketLabelScope, StringComparison.Ordinal))
            .Select(tag => tag.Name));
        await _tickets.UpdateAsync(ticket, autoSave: true);
    }

    private async Task<Tag> FindOrCreateAsync(string name)
    {
        var trimmed = RequireName(name);
        var existing = await _tags.FindByNameAsync(TicketingConsts.TicketLabelScope, Normalize(trimmed), _tenant.Id);
        if (existing != null)
        {
            return existing;
        }

        var tag = await _tagManager.CreateAsync(trimmed, TicketingConsts.TicketLabelScope, tenantId: _tenant.Id);
        await _tags.InsertAsync(tag, autoSave: true);
        return tag;
    }

    private static string RequireName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new BusinessException(TicketingErrorCodes.LabelInvalid);
        }

        return name.Trim();
    }

    private static string Normalize(string name) => name.Trim().ToUpperInvariant();

    private async Task ClearCacheAsync(Guid ticketId)
    {
        var cache = _lazyServiceProvider.LazyGetService<IDistributedCache<TagLinkCacheItem>>();
        if (cache == null)
        {
            return;
        }

        await cache.RemoveAsync(
            TagLinkCacheItem.CreateEntityTagsCacheKey(TicketingConsts.TicketLabelEntityType, ticketId),
            considerUow: true);
    }
}
