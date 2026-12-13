using System.Collections;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Replaces a provider failure with a business error the user can see.
/// Keys, URLs, and stack traces stay in the server log.
/// </summary>
public static class HooshvareProviderErrorSanitizer
{
    private static readonly string[] AllowedDataKeys = ["StatusCode", "Provider", "ModelId", "ApiMode"];

    public static BusinessException Sanitize(Exception exception)
    {
        var retired = EmbeddingProviderFailures.AsRetiredBusinessException(
            ReadStatus(exception),
            ReadBody(exception),
            ReadModel(exception),
            EmbeddingProviderFailures.CapabilityChat);
        if (retired != null)
        {
            var copy = new BusinessException(retired.Code);
            copy.WithData("Model", retired.Data["Model"]!);
            copy.WithData("Capability", retired.Data["Capability"]!);
            copy.WithData("StatusCode", retired.Data["StatusCode"]!);
            return copy;
        }

        // BusinessException in this namespace is the platform subclass. Provider
        // timeouts are thrown as Volo.Abp.BusinessException, which would miss that
        // check and be rewritten as a generic failure.
        if (exception is Volo.Abp.BusinessException business &&
            !string.IsNullOrWhiteSpace(business.Code) &&
            !LlmCallFailure.LooksSensitive(Describe(business)))
        {
            if (ProviderFailureKind.IsGenericProviderFailure(business.Code))
            {
                return RemapProviderFailure(business);
            }

            var copy = new BusinessException(business.Code);
            foreach (var key in AllowedDataKeys)
            {
                if (!business.Data.Contains(key))
                {
                    continue;
                }

                var value = business.Data[key];
                if (value == null || LlmCallFailure.LooksSensitive(value.ToString()))
                {
                    continue;
                }

                copy.WithData(key, value);
            }

            return copy;
        }

        int? status = exception is LlmProviderCallException call ? call.StatusCode : null;
        if (status is null &&
            exception is Volo.Abp.BusinessException failed &&
            failed.Data.Contains("StatusCode") &&
            int.TryParse(failed.Data["StatusCode"]?.ToString(), out var parsed))
        {
            status = parsed;
        }

        var safe = new BusinessException(ProviderFailureKind.CodeFor(status));
        if (status is int code)
        {
            safe.WithData("StatusCode", code);
        }

        return safe;
    }

    private static BusinessException RemapProviderFailure(Volo.Abp.BusinessException business)
    {
        int? status = null;
        if (business.Data.Contains("StatusCode") &&
            int.TryParse(business.Data["StatusCode"]?.ToString(), out var parsed))
        {
            status = parsed;
        }

        var copy = new BusinessException(status is int ? ProviderFailureKind.CodeFor(status) : business.Code);
        if (status is int code)
        {
            copy.WithData("StatusCode", code);
        }

        if (business.Data.Contains("ProviderMessage"))
        {
            var message = business.Data["ProviderMessage"]?.ToString();
            if (!string.IsNullOrWhiteSpace(message) && !LlmCallFailure.LooksSensitive(message))
            {
                copy.WithData("ProviderMessage", message);
            }
        }

        return copy;
    }

    private static int? ReadStatus(Exception exception)
    {
        if (exception is LlmProviderCallException call)
        {
            return call.StatusCode;
        }

        if (exception is Volo.Abp.BusinessException business &&
            business.Data.Contains("StatusCode") &&
            int.TryParse(business.Data["StatusCode"]?.ToString(), out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static string? ReadBody(Exception exception)
    {
        if (exception is Volo.Abp.BusinessException business && business.Data.Contains("ProviderMessage"))
        {
            return business.Data["ProviderMessage"]?.ToString();
        }

        return exception.Message;
    }

    private static string? ReadModel(Exception exception)
    {
        if (exception is Volo.Abp.BusinessException business && business.Data.Contains("ModelId"))
        {
            return business.Data["ModelId"]?.ToString();
        }

        return null;
    }

    private static string Describe(Volo.Abp.BusinessException business)
    {
        var text = business.Code + " " + business.Message;
        foreach (DictionaryEntry entry in business.Data)
        {
            text += " " + entry.Key + " " + entry.Value;
        }

        return text;
    }
}
