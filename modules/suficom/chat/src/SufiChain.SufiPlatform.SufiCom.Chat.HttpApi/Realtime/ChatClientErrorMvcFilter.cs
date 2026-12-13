using System.Reflection;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiCom.Chat.Localization;
using Volo.Abp;
using Volo.Abp.Http;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

/// <summary>
/// Keeps visitor and composer HTTP errors free of exception text. Expected business
/// messages stay. Unexpected failures are logged with a correlation id and replaced.
/// </summary>
public class ChatClientErrorMvcFilter : IAsyncExceptionFilter, IAlwaysRunResultFilter, IOrderedFilter
{
    public const string HandledItemKey = "Sufi.Chat.ClientErrorHandled";

    private readonly IStringLocalizerFactory _localizerFactory;
    private readonly IOptions<AbpLocalizationOptions> _localizationOptions;
    private readonly ILogger<ChatClientErrorMvcFilter> _logger;

    public ChatClientErrorMvcFilter(
        IStringLocalizerFactory localizerFactory,
        IOptions<AbpLocalizationOptions> localizationOptions,
        ILogger<ChatClientErrorMvcFilter> logger)
    {
        _localizerFactory = localizerFactory;
        _localizationOptions = localizationOptions;
        _logger = logger;
    }

    /// <summary>
    /// Exception filters run in reverse order. A high order runs before ABP's filter
    /// so an unexpected exception never reaches the client payload.
    /// </summary>
    public int Order => int.MaxValue;

    public Task OnExceptionAsync(ExceptionContext context)
    {
        if (context.ExceptionHandled)
        {
            return Task.CompletedTask;
        }

        var authorizationFailure = context.Exception.GetType().Name == "AbpAuthorizationException";
        if (!authorizationFailure && !IsUnexpected(context.Exception))
        {
            return Task.CompletedTask;
        }

        var correlationId = ResolveCorrelationId(context.HttpContext, context.Exception);
        var presentation = ChatClientError.Present(
            context.Exception,
            TryLocalize,
            correlationId);
        var statusCode = authorizationFailure
            ? StatusCodes.Status403Forbidden
            : StatusCodes.Status500InternalServerError;

        if (presentation.LogException)
        {
            _logger.LogError(
                context.Exception,
                "Chat client request failed. CorrelationId={CorrelationId} Path={Path}",
                presentation.CorrelationId ?? correlationId,
                context.HttpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning(
                context.Exception,
                "Chat client request was rejected. CorrelationId={CorrelationId} Path={Path}",
                correlationId,
                context.HttpContext.Request.Path);
        }

        context.HttpContext.Items[HandledItemKey] = true;
        if (!context.HttpContext.Response.HasStarted)
        {
            context.HttpContext.Response.StatusCode = statusCode;
            context.HttpContext.Response.Headers[AbpHttpConsts.AbpErrorFormat] = "true";
        }

        context.Result = new ObjectResult(new RemoteServiceErrorResponse(new RemoteServiceErrorInfo
        {
            Code = presentation.Code,
            Message = presentation.Message
        }))
        {
            StatusCode = statusCode
        };
        context.ExceptionHandled = true;
        return Task.CompletedTask;
    }

    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not ObjectResult { Value: RemoteServiceErrorResponse response } ||
            response.Error == null)
        {
            return;
        }

        response.Error.Details = null;
        response.Error.Data = null;

        if (context.HttpContext.Items.ContainsKey(HandledItemKey))
        {
            return;
        }

        if (!ChatClientError.LooksLikeRawExceptionText(response.Error.Message))
        {
            return;
        }

        var exception = context.HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
        var correlationId = ResolveCorrelationId(context.HttpContext, exception);
        var presentation = exception == null
            ? Unexpected(correlationId)
            : ChatClientError.Present(exception, TryLocalize, correlationId);

        if (presentation.LogException && exception != null)
        {
            _logger.LogError(
                exception,
                "Chat client error payload was replaced. CorrelationId={CorrelationId} Path={Path}",
                presentation.CorrelationId,
                context.HttpContext.Request.Path);
        }

        response.Error.Message = presentation.Message;
        if (!string.IsNullOrWhiteSpace(presentation.Code))
        {
            response.Error.Code = presentation.Code;
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }

    private bool TryLocalize(string key, object[]? arguments, out string value)
    {
        foreach (var localizer in ResolveLocalizers())
        {
            var localized = arguments == null || arguments.Length == 0
                ? localizer[key]
                : localizer[key, arguments];
            if (!localized.ResourceNotFound)
            {
                value = localized.Value;
                return true;
            }
        }

        value = string.Empty;
        return false;
    }

    private IEnumerable<IStringLocalizer> ResolveLocalizers()
    {
        var yielded = new HashSet<Type>();
        foreach (var resource in _localizationOptions.Value.Resources.Values)
        {
            if (resource is not LocalizationResource typed ||
                typed.ResourceName is not ("Chat" or "LiveChat" or "ChatPublic"))
            {
                continue;
            }

            if (!yielded.Add(typed.ResourceType))
            {
                continue;
            }

            yield return _localizerFactory.Create(typed.ResourceType);
        }

        if (yielded.Add(typeof(ChatResource)))
        {
            yield return _localizerFactory.Create(typeof(ChatResource));
        }
    }

    private static bool IsUnexpected(Exception exception)
    {
        if (exception.GetType().Name == "AbpValidationException")
        {
            return false;
        }

        var code = exception.GetType().GetProperty("Code")?.GetValue(exception) as string;
        if (!string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        return exception is not IUserFriendlyException ||
               ChatClientError.IsFrameworkGeneratedMessage(exception);
    }

    private static ChatClientErrorPresentation Unexpected(string correlationId)
    {
        return new ChatClientErrorPresentation(
            string.Format("Something went wrong. Please try again. Reference: {0}", correlationId),
            ChatClientError.UnexpectedError,
            correlationId,
            true);
    }

    private static string ResolveCorrelationId(HttpContext httpContext, Exception? exception)
    {
        if (exception?.Data[ChatClientError.CorrelationItemKey] is string existing && existing.Length > 0)
        {
            return existing;
        }

        var id = TryReadCorrelationId(httpContext);
        if (!string.IsNullOrWhiteSpace(id))
        {
            if (exception != null)
            {
                exception.Data[ChatClientError.CorrelationItemKey] = id;
            }

            return id;
        }

        return exception == null
            ? ChatClientError.CreateCorrelationId()
            : ChatClientError.GetOrCreateCorrelationId(exception);
    }

    private static string? TryReadCorrelationId(HttpContext httpContext)
    {
        var providerType = Type.GetType(
            "Volo.Abp.Tracing.ICorrelationIdProvider, Volo.Abp.Tracing",
            throwOnError: false);
        if (providerType == null)
        {
            return null;
        }

        var provider = httpContext.RequestServices.GetService(providerType);
        if (provider == null)
        {
            return null;
        }

        var get = providerType.GetMethod("Get", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
        return get?.Invoke(provider, null) as string;
    }
}
