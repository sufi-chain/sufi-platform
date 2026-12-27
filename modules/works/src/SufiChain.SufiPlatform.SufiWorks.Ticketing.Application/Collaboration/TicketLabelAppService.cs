using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Collaboration;

public class TicketLabelAppService : SufiApplicationService, ITicketLabelAppService
{
    private readonly TicketLabelEditor _labels;

    public TicketLabelAppService(TicketLabelEditor labels)
    {
        _labels = labels;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<TicketLabelItemDto>> GetAsync(Guid ticketId)
    {
        var tags = await _labels.GetTagsAsync(ticketId);
        return tags.Select(tag => new TicketLabelItemDto { Id = tag.Id, Name = tag.Name }).ToList();
    }

    [Authorize]
    public virtual async Task SetNamesAsync(Guid ticketId, TicketLabelNamesInput input)
    {
        if (!await AuthorizationService.IsGrantedAsync(TicketingPermissions.Tickets.Update)
            && !await AuthorizationService.IsGrantedAsync(TicketingPermissions.Tickets.Create))
        {
            throw new AbpAuthorizationException();
        }

        await _labels.SetNamesAsync(ticketId, input.Names ?? []);
    }
}
