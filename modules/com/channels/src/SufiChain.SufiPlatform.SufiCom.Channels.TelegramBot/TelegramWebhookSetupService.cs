using System.Text.Json;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;

/// <summary>
/// Calls Telegram <c>setWebhook</c> and <c>deleteWebhook</c>. It is not a startup job.
/// Calling <c>setWebhook</c> again with the same address is safe.
/// An empty <c>TelegramBot:WebhookUrl</c> reports <see cref="TelegramWebhookSetupStatus.MissingWebhookUrl"/>
/// and does not call Telegram.
/// </summary>
public class TelegramWebhookSetupService : ITelegramWebhookSetupService, ITransientDependency
{
    protected ITelegramBotApiClient Api { get; }
    protected IOptions<TelegramBotOptions> Options { get; }

    public TelegramWebhookSetupService(ITelegramBotApiClient api, IOptions<TelegramBotOptions> options)
    {
        Api = api;
        Options = options;
    }

    public virtual async Task<TelegramWebhookSetupStatus> SetWebhookAsync(TelegramWebhookSetupRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.BotToken))
        {
            return TelegramWebhookSetupStatus.NotAttempted;
        }

        var template = Options.Value.WebhookUrl;
        if (string.IsNullOrWhiteSpace(template))
        {
            return TelegramWebhookSetupStatus.MissingWebhookUrl;
        }

        var url = template
            .Replace("{bindingId}", request.BindingId.ToString("D"), StringComparison.OrdinalIgnoreCase)
            .Replace("{tenantId}", request.TenantId?.ToString("D") ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        var json = JsonSerializer.Serialize(new
        {
            url,
            secret_token = request.WebhookSecret,
            allowed_updates = new[] { "message", "callback_query" }
        });
        await Api.CallAsync(request.BotToken, "setWebhook", json, cancellationToken);
        return TelegramWebhookSetupStatus.Registered;
    }

    public virtual async Task DeleteWebhookAsync(string botToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(botToken))
        {
            return;
        }

        await Api.CallAsync(botToken, "deleteWebhook", "{}", cancellationToken);
    }
}
