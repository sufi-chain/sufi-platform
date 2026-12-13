using System;
using System.Collections.Generic;
using Volo.Abp.Text.Formatting;

namespace SufiChain.SufiPlatform.Branding.Tenancy;

/// <summary>
/// Extracts a single tenant label from a host pattern such as <c>{0}.sufichain.com</c>
/// or <c>stage.{0}.sufichain.com</c>.
/// A match that spans extra labels (<c>stage.console</c> from <c>{0}.sufichain.com</c>)
/// or a reserved infrastructure label (<c>console</c> from <c>stage.{0}.sufichain.com</c>)
/// is not a tenant. Callers must leave the resolve pipeline open in that case.
/// </summary>
public static class TenantHostNameExtractor
{
    public static readonly string[] DefaultReservedLabels =
    {
        "console",
        "pc",
        "stage",
        "harbor",
        "www",
        "api",
        "gw"
    };

    public static bool TryExtractTenantLabel(
        string? host,
        string? domainFormat,
        IReadOnlySet<string>? reservedLabels,
        out string tenantLabel)
    {
        tenantLabel = string.Empty;
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(domainFormat))
        {
            return false;
        }

        var hostName = StripPort(host.Trim().TrimEnd('.'));
        var format = domainFormat.Trim();
        var extractResult = FormattedStringValueExtracter.Extract(hostName, format, ignoreCase: true);
        if (!extractResult.IsMatch || extractResult.Matches.Count == 0)
        {
            return false;
        }

        var value = extractResult.Matches[0].Value?.Trim();
        if (string.IsNullOrWhiteSpace(value) || value.Contains('.', StringComparison.Ordinal))
        {
            return false;
        }

        if (reservedLabels != null && reservedLabels.Contains(value))
        {
            return false;
        }

        tenantLabel = value;
        return true;
    }

    public static HashSet<string> CreateReservedLabelSet(IEnumerable<string>? additionalLabels = null)
    {
        var reserved = new HashSet<string>(DefaultReservedLabels, StringComparer.OrdinalIgnoreCase);
        if (additionalLabels == null)
        {
            return reserved;
        }

        foreach (var label in additionalLabels)
        {
            if (!string.IsNullOrWhiteSpace(label))
            {
                reserved.Add(label.Trim());
            }
        }

        return reserved;
    }

    private static string StripPort(string host)
    {
        if (host.StartsWith("[", StringComparison.Ordinal))
        {
            var end = host.IndexOf(']');
            return end >= 0 ? host[..(end + 1)] : host;
        }

        var colon = host.LastIndexOf(':');
        if (colon <= 0)
        {
            return host;
        }

        var port = host[(colon + 1)..];
        return int.TryParse(port, out _) ? host[..colon] : host;
    }
}
