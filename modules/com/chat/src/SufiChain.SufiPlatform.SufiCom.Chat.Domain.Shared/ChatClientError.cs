using System.Collections;
using System.Reflection;
using Microsoft.Extensions.Localization;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

/// <summary>
/// Chooses the text a visitor or composer client may see. Unexpected failures keep
/// <see cref="Exception.Message"/> on the server and return a localized line plus a
/// correlation id the visitor can quote.
/// </summary>
public static class ChatClientError
{
    public const string UnexpectedError = "Chat:UnexpectedError";
    public const string AccessDenied = "Chat:AccessDenied";
    public const string HubSessionAccessDenied = "Chat:HubSessionAccessDenied";
    public const string HubOperatorAccessDenied = "Chat:HubOperatorAccessDenied";
    public const string HubTurnAccessRequired = "Chat:HubTurnAccessRequired";
    public const string CorrelationItemKey = "Sufi.Chat.ClientCorrelationId";

    private const string LiveChatCodePrefix = "SufiChain.SufiPlatform.SufiWorks.LiveChat:";
    private const string EnglishUnexpected = "Something went wrong. Please try again. Reference: {0}";

    public delegate bool TryLocalize(string key, object[]? arguments, out string value);

    public static TryLocalize Combine(params IStringLocalizer[] localizers)
    {
        return (string key, object[]? arguments, out string value) =>
        {
            foreach (var localizer in localizers)
            {
                if (localizer == null)
                {
                    continue;
                }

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
        };
    }

    public static string CreateCorrelationId()
    {
        return Guid.NewGuid().ToString("N").Substring(0, 12);
    }

    public static IEnumerable<string> LocalizationKeys(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            yield break;
        }

        yield return code;

        if (code.StartsWith(LiveChatCodePrefix, StringComparison.Ordinal))
        {
            yield return "LiveChat:" + code.Substring(LiveChatCodePrefix.Length);
        }
    }

    public static bool LooksLikeRawExceptionText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        if (text.IndexOf("Exception of type ", StringComparison.Ordinal) >= 0)
        {
            return true;
        }

        if (text.IndexOf("was thrown.", StringComparison.Ordinal) >= 0)
        {
            return true;
        }

        if (text.IndexOf("Object reference not set", StringComparison.Ordinal) >= 0)
        {
            return true;
        }

        if (text.IndexOf("See the inner exception", StringComparison.Ordinal) >= 0)
        {
            return true;
        }

        if (text.IndexOf("\n   at ", StringComparison.Ordinal) >= 0 ||
            text.IndexOf("   at ", StringComparison.Ordinal) >= 0)
        {
            return true;
        }

        var colon = text.IndexOf(':');
        if (colon > 0 && colon < 160)
        {
            var head = text.Substring(0, colon);
            if (head.EndsWith("Exception", StringComparison.Ordinal) &&
                head.IndexOf(' ') < 0)
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsFrameworkGeneratedMessage(Exception exception)
    {
        var message = exception.Message ?? string.Empty;
        if (message.Length == 0)
        {
            return true;
        }

        if (message.StartsWith("Exception of type ", StringComparison.Ordinal))
        {
            return true;
        }

        return message.IndexOf(exception.GetType().Name, StringComparison.Ordinal) >= 0 &&
               message.IndexOf("was thrown", StringComparison.Ordinal) >= 0;
    }

    public static ChatClientErrorPresentation Present(
        Exception exception,
        TryLocalize localize,
        string? correlationId = null)
    {
        var current = Unwrap(exception);

        if (TryGetValidationMessage(current, out var validationMessage))
        {
            return new ChatClientErrorPresentation(validationMessage, TryGetCode(current), null, false);
        }

        var code = TryGetCode(current);
        if (IsUserFriendly(current) &&
            !IsFrameworkGeneratedMessage(current) &&
            !LooksLikeRawExceptionText(current.Message) &&
            !string.Equals(current.Message, code, StringComparison.Ordinal))
        {
            return new ChatClientErrorPresentation(current.Message, code, null, false);
        }

        if (TryLocalizeCode(code, localize, out var localized))
        {
            return new ChatClientErrorPresentation(localized, code, null, false);
        }

        if (IsAuthorizationFailure(current) &&
            localize(AccessDenied, null, out var denied) &&
            !string.IsNullOrWhiteSpace(denied))
        {
            return new ChatClientErrorPresentation(denied, AccessDenied, null, true);
        }

        var id = string.IsNullOrWhiteSpace(correlationId)
            ? GetOrCreateCorrelationId(exception)
            : correlationId!;
        var message = localize(UnexpectedError, new object[] { id }, out var unexpected) &&
                      !string.IsNullOrWhiteSpace(unexpected)
            ? unexpected
            : string.Format(EnglishUnexpected, id);

        if (LooksLikeRawExceptionText(message))
        {
            message = string.Format(EnglishUnexpected, id);
        }

        return new ChatClientErrorPresentation(message, UnexpectedError, id, true);
    }

    public static string GetOrCreateCorrelationId(Exception exception)
    {
        if (exception.Data[CorrelationItemKey] is string existing && existing.Length > 0)
        {
            return existing;
        }

        var id = CreateCorrelationId();
        exception.Data[CorrelationItemKey] = id;
        return id;
    }

    private static bool TryLocalizeCode(string? code, TryLocalize localize, out string value)
    {
        foreach (var key in LocalizationKeys(code))
        {
            if (localize(key, null, out value) &&
                !string.IsNullOrWhiteSpace(value) &&
                !LooksLikeRawExceptionText(value))
            {
                return true;
            }
        }

        value = string.Empty;
        return false;
    }

    private static Exception Unwrap(Exception exception)
    {
        if (exception is AggregateException aggregate && aggregate.InnerException != null)
        {
            return Unwrap(aggregate.InnerException);
        }

        if (exception.InnerException != null &&
            exception.GetType().Name == "TargetInvocationException")
        {
            return Unwrap(exception.InnerException);
        }

        return exception;
    }

    private static string? TryGetCode(Exception exception)
    {
        foreach (var iface in exception.GetType().GetInterfaces())
        {
            if (iface.Name != "IHasErrorCode")
            {
                continue;
            }

            var interfaceCode = iface.GetProperty("Code")?.GetValue(exception) as string;
            if (!string.IsNullOrWhiteSpace(interfaceCode))
            {
                return interfaceCode;
            }
        }

        var code = exception.GetType().GetProperty("Code")?.GetValue(exception) as string;
        return string.IsNullOrWhiteSpace(code) ? null : code;
    }

    private static bool IsUserFriendly(Exception exception)
    {
        if (exception is IUserFriendlyException)
        {
            return true;
        }

        foreach (var iface in exception.GetType().GetInterfaces())
        {
            if (iface.Name == "IUserFriendlyException")
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAuthorizationFailure(Exception exception)
    {
        return exception.GetType().Name == "AbpAuthorizationException";
    }

    private static bool TryGetValidationMessage(Exception exception, out string message)
    {
        message = string.Empty;
        if (!string.Equals(exception.GetType().Name, "AbpValidationException", StringComparison.Ordinal))
        {
            return false;
        }

        var errors = exception.GetType().GetProperty("ValidationErrors")?.GetValue(exception) as IEnumerable;
        if (errors == null)
        {
            return false;
        }

        var parts = new List<string>();
        foreach (var error in errors)
        {
            if (error == null)
            {
                continue;
            }

            var errorMessage = error.GetType().GetProperty("ErrorMessage")?.GetValue(error) as string;
            if (string.IsNullOrWhiteSpace(errorMessage) || LooksLikeRawExceptionText(errorMessage))
            {
                continue;
            }

            parts.Add(errorMessage);
        }

        if (parts.Count == 0)
        {
            return false;
        }

        message = string.Join(" ", parts);
        return true;
    }
}

public sealed class ChatClientErrorPresentation
{
    public ChatClientErrorPresentation(string message, string? code, string? correlationId, bool logException)
    {
        Message = message;
        Code = code;
        CorrelationId = correlationId;
        LogException = logException;
    }

    public string Message { get; }

    public string? Code { get; }

    public string? CorrelationId { get; }

    public bool LogException { get; }
}
