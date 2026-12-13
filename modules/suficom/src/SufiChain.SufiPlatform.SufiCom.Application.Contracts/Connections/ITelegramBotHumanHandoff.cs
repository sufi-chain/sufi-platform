namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// In-process handoff for a channel bot update. Not an HTTP API.
/// ChatBot bindings are left to the bot orchestrator when this returns <see cref="TelegramBotHumanHandoffResult.Handled"/> false.
/// </summary>
public interface ITelegramBotHumanHandoff
{
    Task<TelegramBotHumanHandoffResult> TryAcceptAsync(TelegramBotHumanUpdate update, CancellationToken cancellationToken = default);
}

public class TelegramBotHumanUpdate
{
    public Guid ConnectionId { get; set; }

    public Guid? TenantId { get; set; }

    public string? WebhookSecret { get; set; }

    public string RawJson { get; set; } = string.Empty;
}

public class TelegramBotHumanHandoffResult
{
    public bool Handled { get; set; }

    public bool Found { get; set; }

    public bool Authorized { get; set; }
}
