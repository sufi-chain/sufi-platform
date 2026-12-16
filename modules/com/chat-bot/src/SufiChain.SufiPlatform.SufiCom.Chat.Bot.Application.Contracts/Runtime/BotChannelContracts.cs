using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;

/// <summary>
/// Canonical Bot API thread id. Unique per binding and Telegram chat. ConnectionId stays empty.
/// </summary>
public static class BotTelegramThread
{
    public static string Create(Guid bindingId, string chatId)
    {
        return $"tg:{bindingId:D}:{chatId.Trim()}";
    }

    public static bool TryReadBindingId(string? externalThreadId, out Guid bindingId)
    {
        bindingId = Guid.Empty;
        if (string.IsNullOrWhiteSpace(externalThreadId))
        {
            return false;
        }

        var parts = externalThreadId.Split(':', 3);
        return parts.Length == 3
            && string.Equals(parts[0], "tg", StringComparison.Ordinal)
            && Guid.TryParse(parts[1], out bindingId);
    }

    public static bool TryReadChatId(string? externalThreadId, out string chatId)
    {
        chatId = string.Empty;
        if (string.IsNullOrWhiteSpace(externalThreadId))
        {
            return false;
        }

        var parts = externalThreadId.Split(':', 3);
        if (parts.Length != 3 || !string.Equals(parts[0], "tg", StringComparison.Ordinal) || parts[2].Length == 0)
        {
            return false;
        }

        chatId = parts[2];
        return true;
    }
}

public static class BotConnectorNames
{
    public const string Telegram = "Telegram";
}

/// <summary>
/// Drops the browser audio buffer after the visitor approves a transcript.
/// Only the approved text may be sent to the model.
/// </summary>
public static class ChatBotVoiceApproval
{
    public static string? ApproveTranscript(string? transcript, ref byte[]? audio)
    {
        audio = null;
        if (string.IsNullOrWhiteSpace(transcript))
        {
            return null;
        }

        return transcript.Trim();
    }
}

public interface IChatBotAiCompletionSource
{
    Task<ChatBotAiCompletionResult> CompleteAsync(
        ChatBotAiCompletionRequest request,
        CancellationToken cancellationToken = default);
}

public class ChatBotAiCompletionRequest
{
    public Guid ChatSessionId { get; set; }

    public Guid BotDefinitionId { get; set; }

    public string? WorkspaceName { get; set; }

    public string UserText { get; set; } = string.Empty;

    public string? PromptTemplateName { get; set; }
}

public class ChatBotAiCompletionResult
{
    public bool Completed { get; set; }

    public bool Denied { get; set; }

    public string? Text { get; set; }
}

/// <summary>
/// Trusted Bot API update path. Not an HTTP API. The webhook controller calls it after the
/// route tenant and the binding secret match.
/// </summary>
public interface IBotChannelUpdateHandler : IApplicationService
{
    Task<BotChannelUpdateResult> AcceptAsync(BotChannelUpdateInput input);
}

public class BotChannelUpdateInput
{
    public Guid BindingId { get; set; }

    /// <summary>When set, must equal the binding tenant. A mismatch is rejected.</summary>
    public Guid? TenantId { get; set; }

    public string? WebhookSecret { get; set; }

    public string ChatId { get; set; } = string.Empty;

    public string? TelegramUserId { get; set; }

    public string? Text { get; set; }

    public string? CallbackData { get; set; }
}

public class BotChannelUpdateResult
{
    public bool Found { get; set; }

    public bool Authorized { get; set; }

    public Guid BotSessionId { get; set; }

    public Guid ChatSessionId { get; set; }

    public string ExternalThreadId { get; set; } = string.Empty;

    public List<BotChannelReplyDto> Replies { get; set; } = new();
}

public class BotChannelReplyDto
{
    public string Text { get; set; } = string.Empty;

    public List<BotChannelButtonDto> Buttons { get; set; } = new();
}

public class BotChannelButtonDto
{
    public string Label { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;
}

public interface IBotTelegramCredentialReader
{
    Task<BotTelegramCredential?> FindAsync(Guid bindingId, CancellationToken cancellationToken = default);
}

public class BotTelegramCredential
{
    public Guid BindingId { get; set; }

    public Guid? TenantId { get; set; }

    public string BotToken { get; set; } = string.Empty;

    public string? ExternalThreadId { get; set; }
}

public enum TelegramWebhookSetupStatus
{
    NotAttempted = 0,
    Registered = 1,
    MissingWebhookUrl = 2,
    InvalidWebhookUrl = 3
}

public interface ITelegramWebhookSetupService
{
    Task<TelegramWebhookSetupStatus> SetWebhookAsync(TelegramWebhookSetupRequest request, CancellationToken cancellationToken = default);

    Task DeleteWebhookAsync(string botToken, CancellationToken cancellationToken = default);
}

public class TelegramWebhookSetupRequest
{
    public Guid BindingId { get; set; }

    public Guid? TenantId { get; set; }

    public string BotToken { get; set; } = string.Empty;

    public string WebhookSecret { get; set; } = string.Empty;
}
