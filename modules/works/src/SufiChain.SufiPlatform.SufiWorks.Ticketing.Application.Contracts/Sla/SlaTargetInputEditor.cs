using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;

/// <summary>
/// Keeps the SLA dialog's priority fields and the stored target list on the same values.
/// The number fields used to stay at 60/480 while the policy held the seeded 240/1440,
/// and Save wrote the list without the fields (sufi-chain#572).
/// </summary>
public static class SlaTargetInputEditor
{
    public const int DefaultResponseMinutes = 60;
    public const int DefaultResolutionMinutes = 480;

    public static TicketPriority SelectPriority(IReadOnlyList<SlaTargetInputDto> targets)
    {
        if (targets.Any(target => target.Priority == TicketPriority.Normal))
        {
            return TicketPriority.Normal;
        }

        return targets.Count > 0 ? targets[0].Priority : TicketPriority.Normal;
    }

    public static (int ResponseMinutes, int ResolutionMinutes) Read(
        IReadOnlyList<SlaTargetInputDto> targets,
        TicketPriority priority)
    {
        var existing = targets.FirstOrDefault(target => target.Priority == priority);
        return existing == null
            ? (DefaultResponseMinutes, DefaultResolutionMinutes)
            : (existing.ResponseMinutes, existing.ResolutionMinutes);
    }

    /// <summary>
    /// Copies the visible fields onto the target of the same priority.
    /// A priority that is not in the list yet is left for the explicit add action.
    /// </summary>
    public static void ApplyVisibleFields(
        IList<SlaTargetInputDto> targets,
        TicketPriority priority,
        int responseMinutes,
        int resolutionMinutes)
    {
        var existing = targets.FirstOrDefault(target => target.Priority == priority);
        if (existing == null)
        {
            return;
        }

        existing.ResponseMinutes = responseMinutes;
        existing.ResolutionMinutes = resolutionMinutes;
    }
}
