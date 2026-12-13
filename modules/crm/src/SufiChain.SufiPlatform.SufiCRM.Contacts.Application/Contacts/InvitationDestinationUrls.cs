using System;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

/// <summary>
/// Invitation short links only accept an absolute http(s) destination.
/// A stored template may stay relative; the public origin is applied at send time.
/// </summary>
public static class InvitationDestinationUrls
{
    public static string ToAbsolute(string destination, string? origin)
    {
        var value = (destination ?? string.Empty).Trim();
        if (IsAbsoluteHttp(value))
        {
            return value;
        }

        if (value.StartsWith("//", StringComparison.Ordinal) || !value.StartsWith('/'))
        {
            throw new BusinessException(ContactsErrorCodes.InvitationDestinationInvalid);
        }

        if (!IsAbsoluteHttp(origin))
        {
            throw new BusinessException(ContactsErrorCodes.InvitationPublicOriginMissing);
        }

        return origin!.Trim().TrimEnd('/') + value;
    }

    public static string? Preview(string? template, string? origin)
    {
        var value = (template ?? string.Empty).Trim();
        if (value.Length == 0)
        {
            return null;
        }

        if (IsAbsoluteHttp(value))
        {
            return value;
        }

        if (!IsAbsoluteHttp(origin) || value.StartsWith("//", StringComparison.Ordinal) || !value.StartsWith('/'))
        {
            return null;
        }

        return origin!.Trim().TrimEnd('/') + value;
    }

    public static void EnsureValidTemplate(string template)
    {
        var value = (template ?? string.Empty).Trim();
        if (!value.Contains("{InvitationToken}", StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(ContactsErrorCodes.InvitationTemplateMissingToken);
        }

        if (value.StartsWith("//", StringComparison.Ordinal) || (!IsAbsoluteHttp(value) && !value.StartsWith('/')))
        {
            throw new BusinessException(ContactsErrorCodes.InvitationDestinationInvalid);
        }
    }

    public static bool IsAbsoluteHttp(string? value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
