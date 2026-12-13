namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public class TicketAutomationSignal
{
    public Guid TicketId { get; set; }
    public TicketAutomationTriggerKind Trigger { get; set; }
    public TicketAutomationField? ChangedField { get; set; }
    public string? PreviousValue { get; set; }
    public string? CurrentValue { get; set; }
    public Guid? FromStatusId { get; set; }
    public Guid? ToStatusId { get; set; }
}

public interface IUserTicketAutomationEngine
{
    Task EvaluateAsync(TicketAutomationSignal signal, CancellationToken cancellationToken = default);

    Task RunScheduledAsync(DateTime utcNow, CancellationToken cancellationToken = default);
}
