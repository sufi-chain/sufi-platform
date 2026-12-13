using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Authorization.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Localization;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.WorkLogs;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Permissions;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;

/// <summary>
/// Reads stored work logs and stamps the epic from <see cref="ITicketEpicMembershipSource"/>.
/// </summary>
public class TicketHelpDeskWorkLogQuery : IHelpDeskWorkLogQuery, ITransientDependency
{
    private readonly ITicketRepository _tickets;
    private readonly IRepository<TicketWorkLog, Guid> _logs;
    private readonly IIdentityUserRepository _users;
    private readonly ITicketEpicMembershipSource _epics;
    private readonly IRepository<TicketIssueType, Guid> _issueTypes;

    public TicketHelpDeskWorkLogQuery(
        ITicketRepository tickets,
        IRepository<TicketWorkLog, Guid> logs,
        IIdentityUserRepository users,
        ITicketEpicMembershipSource epics,
        IRepository<TicketIssueType, Guid> issueTypes)
    {
        _tickets = tickets;
        _logs = logs;
        _users = users;
        _epics = epics;
        _issueTypes = issueTypes;
    }

    public virtual async Task<IReadOnlyList<HelpDeskWorkLogSnapshot>> GetByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var tickets = await _tickets.GetListAsync(ticket => ticket.ProjectId == projectId, cancellationToken: cancellationToken);
        if (tickets.Count == 0)
        {
            return [];
        }

        var epicByTicket = await HelpDeskBudgetEpicLookup.EpicByTicketAsync(
            tickets, projectId, _epics, _issueTypes, cancellationToken);
        var ticketIds = tickets.Select(ticket => ticket.Id).ToList();
        var logs = await _logs.GetListAsync(log => ticketIds.Contains(log.TicketId), cancellationToken: cancellationToken);
        var roles = new Dictionary<Guid, IReadOnlyList<Guid>>();
        var snapshots = new List<HelpDeskWorkLogSnapshot>(logs.Count);
        foreach (var log in logs)
        {
            if (!roles.TryGetValue(log.UserId, out var roleIds))
            {
                var userRoles = await _users.GetRolesAsync(log.UserId, cancellationToken: cancellationToken);
                roleIds = userRoles.Select(role => role.Id).ToList();
                roles[log.UserId] = roleIds;
            }

            snapshots.Add(new HelpDeskWorkLogSnapshot
            {
                Id = log.Id,
                ProjectId = projectId,
                TicketId = log.TicketId,
                EpicTicketId = epicByTicket.TryGetValue(log.TicketId, out var epicId) ? epicId : null,
                UserId = log.UserId,
                RoleIds = roleIds,
                Hours = log.Minutes / 60m,
                LoggedAt = log.WorkDate
            });
        }

        return snapshots;
    }
}

/// <summary>
/// Reads each ticket's remaining estimate. The assigned agent supplies the person rate when one is set.
/// </summary>
public class TicketHelpDeskRemainingEstimateQuery : IHelpDeskRemainingEstimateQuery, ITransientDependency
{
    private readonly ITicketRepository _tickets;
    private readonly IIdentityUserRepository _users;
    private readonly ITicketEpicMembershipSource _epics;
    private readonly IRepository<TicketIssueType, Guid> _issueTypes;

    public TicketHelpDeskRemainingEstimateQuery(
        ITicketRepository tickets,
        IIdentityUserRepository users,
        ITicketEpicMembershipSource epics,
        IRepository<TicketIssueType, Guid> issueTypes)
    {
        _tickets = tickets;
        _users = users;
        _epics = epics;
        _issueTypes = issueTypes;
    }

    public virtual async Task<IReadOnlyList<HelpDeskRemainingEstimateSlice>> GetByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var tickets = await _tickets.GetListAsync(
            ticket => ticket.ProjectId == projectId && ticket.RemainingEstimateMinutes > 0,
            cancellationToken: cancellationToken);
        var epicByTicket = await HelpDeskBudgetEpicLookup.EpicByTicketAsync(
            tickets, projectId, _epics, _issueTypes, cancellationToken);
        var roles = new Dictionary<Guid, IReadOnlyList<Guid>>();
        var slices = new List<HelpDeskRemainingEstimateSlice>(tickets.Count);
        foreach (var ticket in tickets)
        {
            IReadOnlyList<Guid> roleIds = [];
            if (ticket.AssignedAgentId is { } agentId && agentId != Guid.Empty)
            {
                if (!roles.TryGetValue(agentId, out roleIds!))
                {
                    var userRoles = await _users.GetRolesAsync(agentId, cancellationToken: cancellationToken);
                    roleIds = userRoles.Select(role => role.Id).ToList();
                    roles[agentId] = roleIds;
                }
            }

            slices.Add(new HelpDeskRemainingEstimateSlice
            {
                TicketId = ticket.Id,
                EpicTicketId = epicByTicket.TryGetValue(ticket.Id, out var epicId) ? epicId : null,
                UserId = ticket.AssignedAgentId,
                RoleIds = roleIds,
                Hours = ticket.RemainingEstimateMinutes.GetValueOrDefault() / 60m,
                AsOf = DateTime.UtcNow
            });
        }

        return slices;
    }
}

internal static class HelpDeskBudgetEpicLookup
{
    public static async Task<IReadOnlyDictionary<Guid, Guid>> EpicByTicketAsync(
        IReadOnlyList<Ticket> tickets,
        Guid projectId,
        ITicketEpicMembershipSource epics,
        IRepository<TicketIssueType, Guid> issueTypes,
        CancellationToken cancellationToken)
    {
        var published = HelpDeskBudgetEpicIndex.ByTicket(
            await epics.GetMembershipsAsync(projectId, cancellationToken));
        var types = await issueTypes.GetListAsync(
            type => type.ProjectId == projectId && type.Level == TicketIssueTypeLevel.Epic,
            cancellationToken: cancellationToken);
        var epicTypeIds = types.Select(type => type.Id).ToHashSet();
        return HelpDeskBudgetEpicIndex.WithParents(
            published,
            tickets.Select(ticket => (
                ticket.Id,
                ticket.ParentTicketId,
                ticket.IssueTypeId is { } typeId && epicTypeIds.Contains(typeId))));
    }
}

public class HelpDeskBudgetLedgerLoader : ITransientDependency
{
    private readonly IRepository<ProjectBudget, Guid> _budgets;
    private readonly IRepository<BudgetWorkLogBlockSetting, Guid> _blocks;
    private readonly IRepository<RoleHourlyCostRate, Guid> _roleRates;
    private readonly IRepository<PersonHourlyCostRate, Guid> _personRates;
    private readonly IRepository<BudgetManualCostLine, Guid> _manualCosts;
    private readonly IHelpDeskWorkLogQuery _workLogs;
    private readonly IHelpDeskRemainingEstimateQuery _remaining;

    public HelpDeskBudgetLedgerLoader(
        IRepository<ProjectBudget, Guid> budgets,
        IRepository<BudgetWorkLogBlockSetting, Guid> blocks,
        IRepository<RoleHourlyCostRate, Guid> roleRates,
        IRepository<PersonHourlyCostRate, Guid> personRates,
        IRepository<BudgetManualCostLine, Guid> manualCosts,
        IHelpDeskWorkLogQuery workLogs,
        IHelpDeskRemainingEstimateQuery remaining)
    {
        _budgets = budgets;
        _blocks = blocks;
        _roleRates = roleRates;
        _personRates = personRates;
        _manualCosts = manualCosts;
        _workLogs = workLogs;
        _remaining = remaining;
    }

    public virtual async Task<HelpDeskBudgetLedger> LoadAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return new HelpDeskBudgetLedger
        {
            ProjectId = projectId,
            Budgets = await _budgets.GetListAsync(row => row.ProjectId == projectId, cancellationToken: cancellationToken),
            BlockSettings = await _blocks.GetListAsync(row => row.ProjectId == projectId, cancellationToken: cancellationToken),
            RoleRates = await _roleRates.GetListAsync(row => row.ProjectId == projectId, cancellationToken: cancellationToken),
            PersonRates = await _personRates.GetListAsync(row => row.ProjectId == projectId, cancellationToken: cancellationToken),
            ManualCosts = await _manualCosts.GetListAsync(row => row.ProjectId == projectId, cancellationToken: cancellationToken),
            WorkLogs = await _workLogs.GetByProjectAsync(projectId, cancellationToken),
            RemainingEstimates = await _remaining.GetByProjectAsync(projectId, cancellationToken)
        };
    }
}

public class HelpDeskBudgetAdminDirectory : ITransientDependency
{
    private readonly IPermissionGrantRepository _permissionGrants;
    private readonly IIdentityUserRepository _users;
    private readonly IIdentityRoleRepository _roles;
    private readonly IHelpDeskProjectAccessGrantRepository _projectGrants;

    public HelpDeskBudgetAdminDirectory(
        IPermissionGrantRepository permissionGrants,
        IIdentityUserRepository users,
        IIdentityRoleRepository roles,
        IHelpDeskProjectAccessGrantRepository projectGrants)
    {
        _permissionGrants = permissionGrants;
        _users = users;
        _roles = roles;
        _projectGrants = projectGrants;
    }

    public virtual async Task<IReadOnlyList<Guid>> ListAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var grants = (await _permissionGrants.GetListAsync(includeDetails: false, cancellationToken))
            .Where(grant => grant.Name == HelpDeskPermissions.Budgets.Manage || grant.Name == HelpDeskPermissions.Projects.ViewAll)
            .ToList();
        var viewAllUsers = new HashSet<Guid>();
        var manageUsers = new HashSet<Guid>();
        var viewAllRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var manageRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var grant in grants)
        {
            if (grant.ProviderName == UserPermissionValueProvider.ProviderName &&
                Guid.TryParse(grant.ProviderKey, out var userId))
            {
                if (grant.Name == HelpDeskPermissions.Projects.ViewAll)
                {
                    viewAllUsers.Add(userId);
                }

                if (grant.Name == HelpDeskPermissions.Budgets.Manage)
                {
                    manageUsers.Add(userId);
                }
            }
            else if (grant.ProviderName == RolePermissionValueProvider.ProviderName &&
                     !string.IsNullOrWhiteSpace(grant.ProviderKey))
            {
                if (grant.Name == HelpDeskPermissions.Projects.ViewAll)
                {
                    viewAllRoles.Add(grant.ProviderKey);
                }

                if (grant.Name == HelpDeskPermissions.Budgets.Manage)
                {
                    manageRoles.Add(grant.ProviderKey);
                }
            }
        }

        var roleNames = viewAllRoles.Concat(manageRoles).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (roleNames.Count > 0)
        {
            var roles = await _roles.GetListAsync(roleNames, cancellationToken);
            foreach (var role in roles)
            {
                var members = await _users.GetUserIdListByRoleIdAsync(role.Id, cancellationToken);
                if (viewAllRoles.Contains(role.Name))
                {
                    viewAllUsers.UnionWith(members);
                }

                if (manageRoles.Contains(role.Name))
                {
                    manageUsers.UnionWith(members);
                }
            }
        }

        var projectGrants = await _projectGrants.GetListByProjectAsync(projectId, cancellationToken);
        var access = new Dictionary<Guid, bool>();
        foreach (var userId in manageUsers)
        {
            if (viewAllUsers.Contains(userId))
            {
                access[userId] = true;
                continue;
            }

            var roles = await _users.GetRolesAsync(userId, cancellationToken: cancellationToken);
            var units = await _users.GetOrganizationUnitsAsync(userId, cancellationToken: cancellationToken);
            access[userId] = HelpDeskBudgetAdminSelection.HasProjectAccess(
                userId,
                roles.Select(role => role.Id).ToList(),
                units.Select(unit => unit.Id).ToList(),
                projectGrants);
        }

        return HelpDeskBudgetAdminSelection.Select(
            viewAllUsers,
            manageUsers,
            userId => access.GetValueOrDefault(userId));
    }
}
