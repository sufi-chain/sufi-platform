namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;

/// <summary>
/// Agent presence status. Only <see cref="Online"/> counts as available for auto-assignment.
/// </summary>
public enum AgentPresenceStatus
{
    Online = 0,
    Away = 1,
    Busy = 2,
    Offline = 3
}
