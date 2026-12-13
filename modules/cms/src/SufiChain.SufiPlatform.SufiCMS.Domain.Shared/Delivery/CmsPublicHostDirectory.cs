using System;
using System.Collections.Generic;
using System.Linq;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Host-wide map from a normalized public host to a tenant. The host site (the configured base domain,
/// www, and the stage host) stays on today's tenant. A generated subdomain is {label}.{base domain}.
/// Only verified custom domains are entries. Pending domains are absent, so they do not resolve.
/// </summary>
public static class CmsPublicHostDirectory
{
    public static CmsPublicHostDecision Resolve(
        bool enabled,
        string? host,
        string? baseDomain,
        string? stageHost,
        string? scheme,
        IReadOnlyList<CmsPublicHostTenantRecord> tenants,
        string? mainHost = null)
    {
        var normalized = CmsPublicHosts.Normalize(host);
        var root = CmsPublicHosts.Normalize(baseDomain);
        var stage = CmsPublicHosts.Normalize(stageHost);
        var originScheme = scheme == "http" ? "http" : "https";
        var mainOrigin = MainOriginFor(originScheme, root, mainHost);
        if (!enabled)
        {
            return new CmsPublicHostDecision
            {
                Enabled = false,
                Kind = CmsPublicHostDecisionKind.Disabled,
                RequestedHost = normalized
            };
        }

        if (string.IsNullOrEmpty(normalized) || string.IsNullOrEmpty(root))
        {
            return new CmsPublicHostDecision
            {
                Enabled = true,
                Kind = CmsPublicHostDecisionKind.HostSite,
                RequestedHost = normalized,
                PublicOrigin = string.IsNullOrEmpty(root) ? null : originScheme + "://" + root,
                MainOrigin = mainOrigin
            };
        }

        if (IsHostSite(normalized, root, stage))
        {
            return new CmsPublicHostDecision
            {
                Enabled = true,
                Kind = CmsPublicHostDecisionKind.HostSite,
                RequestedHost = normalized,
                PublicOrigin = originScheme + "://" + normalized,
                MainOrigin = mainOrigin,
                AllowedHosts = HostSiteNames(root, stage)
            };
        }

        var records = tenants ?? Array.Empty<CmsPublicHostTenantRecord>();
        var suffix = "." + root;
        if (normalized.EndsWith(suffix, StringComparison.Ordinal))
        {
            var label = normalized[..^suffix.Length];
            if (IsLabel(label))
            {
                var match = records.FirstOrDefault(record =>
                    string.Equals(record.Label, label, StringComparison.Ordinal));
                if (match != null)
                {
                    return TenantDecision(match, normalized, isSubdomain: true, originScheme, root, mainOrigin);
                }
            }
        }

        foreach (var record in records)
        {
            if (record.VerifiedHosts.Any(item => string.Equals(item, normalized, StringComparison.Ordinal)))
            {
                return TenantDecision(record, normalized, isSubdomain: false, originScheme, root, mainOrigin);
            }
        }

        return new CmsPublicHostDecision
        {
            Enabled = true,
            Kind = CmsPublicHostDecisionKind.Unknown,
            RequestedHost = normalized,
            MainOrigin = mainOrigin
        };
    }

    public static bool ShouldReject(CmsPublicHostDecision decision) =>
        decision.Enabled
        && decision.Kind == CmsPublicHostDecisionKind.Unknown
        && !string.IsNullOrEmpty(decision.RequestedHost);

    public static CmsPublicHostRedirect? SubdomainToCustom(CmsPublicHostDecision decision, string path)
    {
        if (!decision.Enabled
            || decision.Kind != CmsPublicHostDecisionKind.Tenant
            || !decision.IsSubdomain
            || !decision.HasVerifiedCustom
            || string.IsNullOrEmpty(decision.PublicOrigin))
        {
            return null;
        }

        return new CmsPublicHostRedirect
        {
            FromPath = path,
            ToPath = Join(decision.PublicOrigin, path)
        };
    }

    public static CmsPublicHostRedirect? HostSitePath(CmsPublicHostDecision decision, string path, bool hostHasContent)
    {
        if (!decision.Enabled
            || decision.Kind != CmsPublicHostDecisionKind.Tenant
            || !hostHasContent
            || string.IsNullOrEmpty(decision.MainOrigin))
        {
            return null;
        }

        return new CmsPublicHostRedirect
        {
            FromPath = path,
            ToPath = Join(decision.MainOrigin, path)
        };
    }

    /// <summary>
    /// A bare custom domain is not the platform base, not www, not the stage host, and not a tenant subdomain.
    /// </summary>
    public static bool IsCustomDomain(string? host, string? baseDomain, string? stageHost)
    {
        var normalized = CmsPublicHosts.Normalize(host);
        var root = CmsPublicHosts.Normalize(baseDomain);
        var stage = CmsPublicHosts.Normalize(stageHost);
        if (string.IsNullOrEmpty(normalized) || string.IsNullOrEmpty(root) || normalized.IndexOf('.') < 0)
        {
            return false;
        }

        if (IsHostSite(normalized, root, stage))
        {
            return false;
        }

        if (normalized.Equals(root, StringComparison.Ordinal) || normalized.EndsWith("." + root, StringComparison.Ordinal))
        {
            return false;
        }

        if (!string.IsNullOrEmpty(stage)
            && (normalized.Equals(stage, StringComparison.Ordinal) || normalized.EndsWith("." + stage, StringComparison.Ordinal)))
        {
            return false;
        }

        return IsDnsHost(normalized);
    }

    public static string? TenantLabel(string? primarySubdomain, string? normalizedName)
    {
        var fromSubdomain = DnsLabel(primarySubdomain);
        if (fromSubdomain != null)
        {
            return fromSubdomain;
        }

        return DnsLabel(normalizedName);
    }

    private static CmsPublicHostDecision TenantDecision(
        CmsPublicHostTenantRecord record,
        string requestedHost,
        bool isSubdomain,
        string scheme,
        string root,
        string? mainOrigin)
    {
        var subdomain = string.IsNullOrEmpty(record.Label) ? null : record.Label + "." + root;
        var verified = record.VerifiedHosts
            .Select(CmsPublicHosts.Normalize)
            .Where(host => !string.IsNullOrEmpty(host))
            .Select(host => host!)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var canonical = verified.FirstOrDefault();
        var originHost = !isSubdomain && verified.Contains(requestedHost, StringComparer.Ordinal)
            ? requestedHost
            : canonical ?? subdomain;
        var allowed = new List<string>();
        if (!string.IsNullOrEmpty(subdomain))
        {
            allowed.Add(subdomain);
        }

        allowed.AddRange(verified);
        return new CmsPublicHostDecision
        {
            Enabled = true,
            Kind = CmsPublicHostDecisionKind.Tenant,
            RequestedHost = requestedHost,
            TenantId = record.Id,
            IsSubdomain = isSubdomain,
            HasVerifiedCustom = canonical != null,
            CanonicalHost = canonical ?? subdomain,
            PublicOrigin = string.IsNullOrEmpty(originHost) ? null : scheme + "://" + originHost,
            MainOrigin = mainOrigin,
            AllowedHosts = allowed
        };
    }

    private static bool IsHostSite(string host, string root, string? stage)
    {
        if (host.Equals(root, StringComparison.Ordinal) || host.Equals("www." + root, StringComparison.Ordinal))
        {
            return true;
        }

        return !string.IsNullOrEmpty(stage) && host.Equals(stage, StringComparison.Ordinal);
    }

    private static IReadOnlyList<string> HostSiteNames(string root, string? stage)
    {
        var names = new List<string> { root, "www." + root };
        if (!string.IsNullOrEmpty(stage))
        {
            names.Add(stage);
        }

        return names;
    }

    private static bool IsLabel(string label) => DnsLabel(label) == label;

    private static string? DnsLabel(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var label = value.Trim().Trim('.').ToLowerInvariant();
        if (label.Length is 0 or > 63 || label.IndexOf('.') >= 0)
        {
            return null;
        }

        if (label.StartsWith('-') || label.EndsWith('-'))
        {
            return null;
        }

        foreach (var character in label)
        {
            var ok = character is >= 'a' and <= 'z' or >= '0' and <= '9' or '-';
            if (!ok)
            {
                return null;
            }
        }

        return label;
    }

    private static bool IsDnsHost(string host)
    {
        var labels = host.Split('.');
        return labels.Length >= 2 && labels.All(label => DnsLabel(label) == label);
    }

    private static string? MainOriginFor(string scheme, string? root, string? mainHost)
    {
        var name = CmsPublicHosts.Normalize(mainHost);
        if (string.IsNullOrEmpty(name))
        {
            name = root;
        }

        return string.IsNullOrEmpty(name) ? null : scheme + "://" + name;
    }

    private static string Join(string origin, string path)
    {
        var suffix = string.IsNullOrEmpty(path) ? "/" : (path.StartsWith('/') ? path : "/" + path);
        return origin.TrimEnd('/') + suffix;
    }
}

public enum CmsPublicHostDecisionKind
{
    Disabled = 0,
    HostSite = 1,
    Tenant = 2,
    Unknown = 3
}

public sealed class CmsPublicHostDecision
{
    public bool Enabled { get; set; }
    public CmsPublicHostDecisionKind Kind { get; set; }
    public string? RequestedHost { get; set; }
    public Guid? TenantId { get; set; }
    public bool IsSubdomain { get; set; }
    public bool HasVerifiedCustom { get; set; }
    public string? CanonicalHost { get; set; }
    public string? PublicOrigin { get; set; }
    public string? MainOrigin { get; set; }
    public IReadOnlyList<string> AllowedHosts { get; set; } = Array.Empty<string>();
}

public sealed class CmsPublicHostTenantRecord
{
    public Guid Id { get; set; }
    public string? Label { get; set; }
    public IReadOnlyList<string> VerifiedHosts { get; set; } = Array.Empty<string>();
}

public sealed class CmsPublicHostRedirect
{
    public string FromPath { get; set; } = "/";
    public string ToPath { get; set; } = "/";
    public int StatusCode { get; set; } = 301;
}
