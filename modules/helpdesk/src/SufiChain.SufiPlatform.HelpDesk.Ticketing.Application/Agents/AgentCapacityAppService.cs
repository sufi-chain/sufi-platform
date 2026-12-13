using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.Authorization;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Agents;

public class AgentCapacityAppService : SufiApplicationService, IAgentCapacityAppService
{
    private readonly IAgentCapacityRepository _capacityRepository;
    private readonly ITicketRepository _ticketRepository;
    private readonly IIdentityUserRepository _userRepository;

    public AgentCapacityAppService(
        IAgentCapacityRepository capacityRepository,
        ITicketRepository ticketRepository,
        IIdentityUserRepository userRepository)
    {
        _capacityRepository = capacityRepository;
        _ticketRepository = ticketRepository;
        _userRepository = userRepository;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<AgentCapacityDto> GetMineAsync()
    {
        return await MapUserAsync(CurrentUser.GetId(), displayName: null);
    }

    [Authorize(TicketingPermissions.ManageAgentPresence)]
    public virtual async Task<List<AgentCapacityDto>> GetListAsync()
    {
        await EnsureCanManageAsync();
        var users = await _userRepository.GetListAsync();
        var rows = new List<AgentCapacityDto>();
        foreach (var user in users.Where(user => user.IsActive).OrderBy(user => user.UserName, StringComparer.Ordinal))
        {
            rows.Add(await MapUserAsync(user.Id, DisplayName(user)));
        }

        return rows;
    }

    [Authorize(TicketingPermissions.ManageAgentPresence)]
    public virtual async Task<AgentCapacityDto> SetAsync(SetAgentCapacityInput input)
    {
        await EnsureCanManageAsync();
        var existing = await _capacityRepository.FindByUserAsync(input.UserId, CurrentTenant.Id);
        if (existing == null)
        {
            existing = new AgentCapacity(GuidGenerator.Create(), input.UserId, input.MaxOpenTickets, CurrentTenant.Id);
            await _capacityRepository.InsertAsync(existing, autoSave: true);
        }
        else
        {
            existing.SetMaxOpenTickets(input.MaxOpenTickets);
            await _capacityRepository.UpdateAsync(existing, autoSave: true);
        }

        var user = await _userRepository.FindAsync(input.UserId);
        return await MapUserAsync(input.UserId, user == null ? null : DisplayName(user));
    }

    protected virtual async Task EnsureCanManageAsync()
    {
        if (!await AuthorizationService.IsGrantedAsync(TicketingPermissions.ManageAgentPresence))
        {
            throw new AbpAuthorizationException(
                TicketingPermissions.ManageAgentPresence,
                TicketingPermissions.ManageAgentPresence);
        }
    }

    protected virtual async Task<AgentCapacityDto> MapUserAsync(Guid userId, string? displayName)
    {
        var capacity = await _capacityRepository.FindByUserAsync(userId, CurrentTenant.Id);
        return new AgentCapacityDto
        {
            UserId = userId,
            DisplayName = displayName ?? string.Empty,
            OpenTickets = await _ticketRepository.GetOpenCountByAgentAsync(userId),
            MaxOpenTickets = capacity?.MaxOpenTickets ?? TicketingConsts.DefaultAgentCapacity
        };
    }

    protected static string DisplayName(IdentityUser user)
    {
        var name = $"{user.Name} {user.Surname}".Trim();
        return string.IsNullOrWhiteSpace(name) ? user.UserName : name;
    }
}
