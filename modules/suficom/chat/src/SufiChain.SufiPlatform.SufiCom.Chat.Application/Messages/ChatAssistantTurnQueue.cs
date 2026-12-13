using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Messages;

/// <summary>
/// Leaves the distributed-event inbox as soon as a user message is accepted.
/// The AI call runs on a session lane so one slow turn does not block other sessions.
/// </summary>
public class ChatAssistantTurnQueue : ISingletonDependency
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ChatAssistantTurnQueue> _logger;
    private readonly ChatAssistantSessionLanes _lanes = new();

    public ChatAssistantTurnQueue(
        IServiceScopeFactory scopeFactory,
        ILogger<ChatAssistantTurnQueue> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public virtual void Enqueue(ChatMessageSentEto eventData)
    {
        // Copy now. The lane runs after the handler returns, and the bus may
        // reuse or mutate the instance. A shared reference made the second
        // turn look like a duplicate of the first and the idempotency store
        // skipped it.
        var captured = Clone(eventData);
        // The lane suppresses execution-context flow so a request unit of work
        // cannot leak into the background turn. The event carries the sender
        // culture from the request that published it. Ambient culture is the
        // fallback for events that did not store one.
        var culture = ResolveCulture(captured.UiCulture) ?? CultureInfo.CurrentCulture;
        var uiCulture = ResolveCulture(captured.UiCulture) ?? CultureInfo.CurrentUICulture;
        _lanes.Enqueue(captured.SessionId, () => ProcessAsync(captured, culture, uiCulture));
    }

    private static ChatMessageSentEto Clone(ChatMessageSentEto source)
    {
        return new ChatMessageSentEto
        {
            Id = source.Id,
            TenantId = source.TenantId,
            OccurredAt = source.OccurredAt,
            EventVersion = source.EventVersion,
            CorrelationId = source.CorrelationId,
            CausationId = source.CausationId,
            Source = source.Source,
            SourceId = source.SourceId,
            TraceParent = source.TraceParent,
            TraceState = source.TraceState,
            Headers = source.Headers == null
                ? null
                : new Dictionary<string, string>(source.Headers),
            MessageId = source.MessageId,
            SessionId = source.SessionId,
            SenderKind = source.SenderKind,
            SenderUserId = source.SenderUserId,
            AnonymousVisitorId = source.AnonymousVisitorId,
            IsInternal = source.IsInternal,
            AttachmentFileIds = source.AttachmentFileIds?.ToList() ?? new List<Guid>(),
            SentAt = source.SentAt,
            ModelConfigurationId = source.ModelConfigurationId,
            ReasoningEffort = source.ReasoningEffort,
            UiCulture = source.UiCulture
        };
    }

    private static CultureInfo? ResolveCulture(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        try
        {
            return CultureInfo.GetCultureInfo(name);
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }

    private async Task ProcessAsync(ChatMessageSentEto eventData, CultureInfo culture, CultureInfo uiCulture)
    {
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture;
            using var scope = _scopeFactory.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<IChatAssistantTurnProcessor>();
            await processor.ProcessAsync(eventData);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Chat assistant turn failed before it could report an error. SessionId={SessionId}, MessageId={MessageId}",
                eventData.SessionId,
                eventData.MessageId);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }
}
