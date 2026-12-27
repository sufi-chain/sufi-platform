using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

/// <summary>
/// Context for rule-based priority evaluation.
/// </summary>
public class TicketPriorityContext
{
    public Guid TicketId { get; set; }
    public Guid? TenantId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid? RequesterUserId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public bool RequesterIsVip { get; set; }
    public TicketChannelOrigin ChannelOrigin { get; set; }
    public TicketPriority FallbackPriority { get; set; } = TicketPriority.Normal;
}

/// <summary>
/// Decides a ticket's priority up front so channels don't reinvent it.
/// </summary>
public interface IPriorityEngine
{
    Task<TicketPriority> EvaluateAsync(TicketPriorityContext context, CancellationToken cancellationToken = default);
}
