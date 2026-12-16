using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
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
    protected ILogger Logger { get; }

    public TelegramWebhookSetupService(
        ITelegramBotApiClient api,
        IOptions<TelegramBotOptions> options,
        ILogger<TelegramWebhookSetupService>? logger = null)
    {
        Api = api;
        Options = options;
        Logger = logger ?? NullLogger<TelegramWebhookSetupService>.Instance;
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

        if (!TelegramWebhookUrl.TryExpand(template, request.BindingId, out var url))
        {
            Logger.LogWarning("Telegram webhook template does not match {MappedPath}.", TelegramWebhookUrl.MappedPath);
            return TelegramWebhookSetupStatus.InvalidWebhookUrl;
        }

        Logger.LogInformation("Registering Telegram webhook at {WebhookUrl}.", url);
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
