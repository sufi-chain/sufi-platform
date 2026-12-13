using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

public interface ITicketEpicMembershipSource
{
    Task<IReadOnlyList<TicketEpicMembership>> GetMembershipsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
}

public class NullTicketEpicMembershipSource : ITicketEpicMembershipSource, ITransientDependency
{
    public Task<IReadOnlyList<TicketEpicMembership>> GetMembershipsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<TicketEpicMembership>>([]);
    }
}
