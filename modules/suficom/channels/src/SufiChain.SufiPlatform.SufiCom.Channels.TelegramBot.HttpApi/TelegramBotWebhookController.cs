using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using SufiChain.SufiPlatform.SufiCom.Connections;

namespace SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;

/// <summary>
/// Trusted Bot API ingest. Anonymous callers must present the binding webhook secret.
/// This is not the TDLib <c>integration-api/telegram-bridge</c> route.
/// </summary>
[AllowAnonymous]
[Route("api/suficom/channels/telegram")]
public class TelegramBotWebhookController : SufiControllerBase
{
    public const string SecretHeader = "X-Telegram-Bot-Api-Secret-Token";

    protected IBotChannelUpdateHandler Updates { get; }
    protected ITelegramBotApiClient Api { get; }
    protected IBotTelegramCredentialReader Credentials { get; }

    public TelegramBotWebhookController(
        IBotChannelUpdateHandler updates,
        ITelegramBotApiClient api,
        IBotTelegramCredentialReader credentials)
    {
        Updates = updates;
        Api = api;
        Credentials = credentials;
    }

    [HttpPost("webhook/{tenantId:guid}/{bindingId:guid}")]
    public virtual Task<IActionResult> WebhookAsync(Guid tenantId, Guid bindingId)
    {
        return AcceptAsync(bindingId, tenantId);
    }

    [HttpPost("bridge/{bindingId:guid}")]
    [TelegramBotBridgeHmac]
    public virtual Task<IActionResult> BridgeAsync(Guid bindingId)
    {
        return AcceptAsync(bindingId, tenantId: null);
    }

    protected virtual async Task<IActionResult> AcceptAsync(Guid bindingId, Guid? tenantId)
    {
        var secret = Request.Headers[SecretHeader].ToString();
        Request.EnableBuffering();
        string raw;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true))
        {
            raw = await reader.ReadToEndAsync();
        }

        Request.Body.Position = 0;
        var handoff = LazyServiceProvider.LazyGetService<ITelegramBotHumanHandoff>();
        if (handoff != null)
        {
            var human = await handoff.TryAcceptAsync(new TelegramBotHumanUpdate
            {
                ConnectionId = bindingId,
                TenantId = tenantId,
                WebhookSecret = secret,
                RawJson = raw
            });
            if (human.Handled)
            {
                if (!human.Found)
                {
                    return NotFound();
                }

                if (!human.Authorized)
                {
                    return Unauthorized();
                }

                return Ok();
            }
        }

        using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
        var root = document.RootElement;
        var parsed = TelegramUpdateReader.Read(root);
        var result = await Updates.AcceptAsync(new BotChannelUpdateInput
        {
            BindingId = bindingId,
            TenantId = tenantId,
            WebhookSecret = secret,
            ChatId = parsed.ChatId,
            TelegramUserId = parsed.UserId,
            Text = parsed.Text,
            CallbackData = parsed.CallbackData
        });

        if (!result.Found)
        {
            return NotFound();
        }

        if (!result.Authorized)
        {
            return Unauthorized();
        }

        try
        {
            var credential = await Credentials.FindAsync(bindingId);
            if (credential != null && !string.IsNullOrWhiteSpace(parsed.CallbackQueryId))
            {
                await Api.CallAsync(
                    credential.BotToken,
                    "answerCallbackQuery",
                    JsonSerializer.Serialize(new { callback_query_id = parsed.CallbackQueryId }));
            }

            if (credential != null)
            {
                foreach (var reply in result.Replies)
                {
                    foreach (var part in TelegramBotChannelConnector.Split(reply.Text))
                    {
                        var payload = new Dictionary<string, object?>
                        {
                            ["chat_id"] = parsed.ChatId,
                            ["text"] = part
                        };
                        var markup = InlineKeyboard(reply);
                        if (markup != null && part == reply.Text)
                        {
                            payload["reply_markup"] = markup;
                        }

                        await Api.CallAsync(credential.BotToken, "sendMessage", JsonSerializer.Serialize(payload));
                    }
                }
            }
        }
        catch (Exception)
        {
            // The update is already stored. A failure response would make Telegram deliver it again.
            Logger.LogWarning("Telegram Bot API send failed after the update was stored for binding {BindingId}.", bindingId);
        }

        return Ok();
    }

    protected virtual object? InlineKeyboard(BotChannelReplyDto reply)
    {
        var rows = new List<object>();
        foreach (var button in reply.Buttons)
        {
            if (string.IsNullOrWhiteSpace(button.Value) || Encoding.UTF8.GetByteCount(button.Value) > 64)
            {
                continue;
            }

            rows.Add(new[]
            {
                new Dictionary<string, string>
                {
                    ["text"] = button.Label,
                    ["callback_data"] = button.Value
                }
            });
        }

        return rows.Count == 0 ? null : new Dictionary<string, object> { ["inline_keyboard"] = rows };
    }
}

/// <summary>
/// HMAC for ForeignHost to Iran Bot API bridge callbacks. Separate from the TDLib bridge attribute.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class TelegramBotBridgeHmacAttribute : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var services = context.HttpContext.RequestServices;
        var sharedKey = services.GetService<IConfiguration>()?["ForeignHost:Hmac:SharedKey"];
        if (string.IsNullOrWhiteSpace(sharedKey))
        {
            var environment = services.GetService<IWebHostEnvironment>();
            if (environment != null && environment.IsDevelopment())
            {
                return;
            }

            context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
            return;
        }

        var request = context.HttpContext.Request;
        request.EnableBuffering();
        var signature = request.Headers[TelegramHmac.SignatureHeader].ToString();
        var timestamp = request.Headers[TelegramHmac.TimestampHeader].ToString();
        if (string.IsNullOrWhiteSpace(signature) || !TelegramHmac.IsTimestampValid(timestamp))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        request.Body.Position = 0;
        using var buffer = new MemoryStream();
        await request.Body.CopyToAsync(buffer);
        request.Body.Position = 0;
        var expected = TelegramHmac.ComputeSignature(
            request.Method,
            request.Path.Value ?? "/",
            timestamp,
            buffer.ToArray(),
            sharedKey);
        var expectedBytes = Encoding.ASCII.GetBytes(expected);
        var actualBytes = Encoding.ASCII.GetBytes(signature.Trim().ToLowerInvariant());
        if (expectedBytes.Length != actualBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
        {
            context.Result = new UnauthorizedResult();
        }
    }
}
