namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;

public class AgentCapacityDto
{
    public Guid UserId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public int OpenTickets { get; set; }

    public int MaxOpenTickets { get; set; }
}

public class SetAgentCapacityInput
{
    public Guid UserId { get; set; }

    public int MaxOpenTickets { get; set; }
}
