namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;

/// <summary>
/// Kind of SLA threshold the orchestrator is reacting to.
/// </summary>
public enum SlaThresholdKind
{
    AtRisk = 0,
    Breached = 1,
    PeriodicBreachReminder = 2
}
