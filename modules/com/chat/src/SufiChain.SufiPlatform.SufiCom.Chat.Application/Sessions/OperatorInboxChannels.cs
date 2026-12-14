using SufiChain.SufiPlatform.SufiCom.BusinessChannels;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

/// <summary>
/// Which business channels an operator sees in the Chat operator inbox.
/// A team member sees channels whose owning team is one of their organization units.
/// An inbox admin sees every channel. Transfer targets are enabled channels that have a queue.
/// </summary>
public static class OperatorInboxChannels
{
    public static IReadOnlyList<Channel> ForInbox(
        IEnumerable<Channel> channels,
        IReadOnlyCollection<Guid> teamIds,
        bool seesAllTeams)
    {
        return channels
            .Where(channel => seesAllTeams || BelongsToTeam(channel, teamIds))
            .OrderBy(channel => channel.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static IReadOnlyList<Channel> ForTransfer(IEnumerable<Channel> channels)
    {
        return channels
            .Where(channel => channel.IsEnabled && channel.DefaultQueueId is Guid queueId && queueId != Guid.Empty)
            .OrderBy(channel => channel.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool BelongsToTeam(Channel channel, IReadOnlyCollection<Guid> teamIds)
    {
        return channel.OwningTeamId is Guid teamId && teamId != Guid.Empty && teamIds.Contains(teamId);
    }
}
