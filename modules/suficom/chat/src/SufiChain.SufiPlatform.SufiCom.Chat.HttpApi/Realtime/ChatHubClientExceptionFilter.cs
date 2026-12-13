using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiCom.Chat.Localization;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

/// <summary>
/// SignalR sends <see cref="Exception.Message"/> to the caller. This filter replaces
/// hub failures with a localized line so exception text never leaves the server.
/// </summary>
public class ChatHubClientExceptionFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        try
        {
            return await next(invocationContext);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw ToClientException(invocationContext.ServiceProvider, invocationContext.HubMethodName, exception);
        }
    }

    public async Task OnConnectedAsync(HubLifetimeContext context, Func<HubLifetimeContext, Task> next)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw ToClientException(context.ServiceProvider, "OnConnectedAsync", exception);
        }
    }

    private static Exception ToClientException(IServiceProvider services, string hubMethod, Exception exception)
    {
        if (exception is HubException hubException &&
            !ChatClientError.LooksLikeRawExceptionText(hubException.Message))
        {
            return hubException;
        }

        var logger = services.GetRequiredService<ILogger<ChatHubClientExceptionFilter>>();
        var presentation = ChatClientError.Present(
            exception,
            (string key, object[]? arguments, out string value) =>
                TryLocalize(services, key, arguments, out value));

        if (presentation.LogException)
        {
            logger.LogError(
                exception,
                "Chat hub method {HubMethod} failed. CorrelationId={CorrelationId}",
                hubMethod,
                presentation.CorrelationId);
        }
        else
        {
            logger.LogWarning(
                exception,
                "Chat hub method {HubMethod} was rejected.",
                hubMethod);
        }

        return new HubException(presentation.Message);
    }

    private static bool TryLocalize(IServiceProvider services, string key, object[]? arguments, out string value)
    {
        var factory = services.GetRequiredService<IStringLocalizerFactory>();
        var options = services.GetRequiredService<IOptions<AbpLocalizationOptions>>().Value;
        foreach (var resource in options.Resources.Values)
        {
            if (resource is not LocalizationResource typed ||
                typed.ResourceName is not ("Chat" or "LiveChat" or "ChatPublic"))
            {
                continue;
            }

            var localized = Localize(factory.Create(typed.ResourceType), key, arguments);
            if (!localized.ResourceNotFound)
            {
                value = localized.Value;
                return true;
            }
        }

        var fallback = Localize(factory.Create(typeof(ChatResource)), key, arguments);
        if (!fallback.ResourceNotFound)
        {
            value = fallback.Value;
            return true;
        }

        value = string.Empty;
        return false;
    }

    private static LocalizedString Localize(IStringLocalizer localizer, string key, object[]? arguments)
    {
        return arguments == null || arguments.Length == 0
            ? localizer[key]
            : localizer[key, arguments];
    }
}
