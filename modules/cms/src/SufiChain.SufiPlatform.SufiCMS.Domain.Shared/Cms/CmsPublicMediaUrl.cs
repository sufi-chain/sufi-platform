using System;
using System.Globalization;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Absolute media URL on the tenant public host. The editor origin (console or PanelHost) is not used.
/// A verified custom domain wins. Otherwise the origin is <c>{tenant}.{baseDomain}</c>, the same rule as
/// <see cref="CmsPublicHostDirectory"/>. ABP expands <c>{{tenantName}}</c> and <c>{0}</c> in the public app root.
/// </summary>
public static class CmsPublicMediaUrl
{
    public const string PublicAppName = "Public";

    /// <summary>
    /// Public application root from <c>App:PublicHostUrl</c>, then the OpenIddict public-host root.
    /// A concrete origin such as <c>https://stage.sufichain.com</c> is kept. A tenant placeholder is kept.
    /// Null means the caller should synthesize <c>https://{{tenantName}}.{baseDomain}</c>.
    /// </summary>
    public static string? ConfiguredPublicRoot(string? publicHostUrl, string? openIddictRoot)
    {
        var configured = string.IsNullOrWhiteSpace(publicHostUrl) ? openIddictRoot : publicHostUrl;
        if (string.IsNullOrWhiteSpace(configured))
        {
            return null;
        }

        configured = configured.Trim();
        if (configured.Contains("{0}", StringComparison.Ordinal)
            || configured.Contains("{{tenantName}}", StringComparison.Ordinal)
            || configured.Contains("{{tenantId}}", StringComparison.Ordinal))
        {
            return configured;
        }

        if (Uri.TryCreate(configured, UriKind.Absolute, out var absolute)
            && (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
        {
            return absolute.GetLeftPart(UriPartial.Authority);
        }

        return null;
    }

    public static string Absolute(
        string? editorOrigin,
        string? publicRoot,
        string? tenantLabel,
        string? customDomain,
        Guid fileId,
        string? fileName = null,
        string? baseDomain = null,
        string? scheme = null)
    {
        _ = editorOrigin;
        var origin = Origin(publicRoot, tenantLabel, customDomain, baseDomain, scheme);
        return CmsUrls.AbsoluteMedia(origin, fileId, fileName);
    }

    public static string? Origin(
        string? publicRoot,
        string? tenantLabel,
        string? customDomain,
        string? baseDomain,
        string? scheme)
    {
        var rootDomain = string.IsNullOrWhiteSpace(baseDomain)
            ? "sufichain.com"
            : baseDomain.Trim().Trim('.').ToLowerInvariant();
        var label = CmsPublicHostDirectory.TenantLabel(tenantLabel, null);
        var expanded = Expand(publicRoot, label);
        Uri? absolute = null;
        if (!string.IsNullOrWhiteSpace(expanded)
            && Uri.TryCreate(expanded, UriKind.Absolute, out var parsed)
            && (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps))
        {
            absolute = parsed;
        }

        var urlScheme = absolute?.Scheme
            ?? (string.Equals(scheme, "http", StringComparison.OrdinalIgnoreCase) ? "http" : "https");
        var custom = CmsPublicHosts.Normalize(customDomain);
        if (!string.IsNullOrEmpty(custom) && CmsPublicHostDirectory.IsCustomDomain(custom, rootDomain, null))
        {
            return Authority(urlScheme, custom, port: null);
        }

        if (label != null)
        {
            var generated = label + "." + rootDomain;
            if (absolute != null && absolute.Host.Equals(generated, StringComparison.OrdinalIgnoreCase))
            {
                return Authority(absolute.Scheme, absolute.Host, PortOrNull(absolute));
            }

            return Authority(urlScheme, generated, port: null);
        }

        if (absolute != null && !IsEditorHost(absolute.Host))
        {
            return Authority(absolute.Scheme, absolute.Host, PortOrNull(absolute));
        }

        return Authority(urlScheme, rootDomain, port: null);
    }

    private static string? Expand(string? template, string? tenantLabel)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            return null;
        }

        var value = template.Trim();
        value = ReplacePlaceholder(value, "{{tenantName}}", tenantLabel);
        value = ReplacePlaceholder(value, "{0}", tenantLabel);
        return value;
    }

    private static string ReplacePlaceholder(string template, string placeholder, string? replacement)
    {
        if (template.IndexOf(placeholder, StringComparison.Ordinal) < 0)
        {
            return template;
        }

        if (string.IsNullOrEmpty(replacement))
        {
            return template
                .Replace(placeholder + ".", string.Empty, StringComparison.Ordinal)
                .Replace(placeholder, string.Empty, StringComparison.Ordinal);
        }

        return template.Replace(placeholder, replacement, StringComparison.Ordinal);
    }

    private static bool IsEditorHost(string host)
    {
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var dot = host.IndexOf('.');
        var label = dot < 0 ? host : host[..dot];
        return label.Equals("console", StringComparison.OrdinalIgnoreCase)
            || label.Equals("panel", StringComparison.OrdinalIgnoreCase)
            || label.Equals("app", StringComparison.OrdinalIgnoreCase)
            || label.Equals("platform", StringComparison.OrdinalIgnoreCase);
    }

    private static string? PortOrNull(Uri uri) =>
        uri.IsDefaultPort ? null : uri.Port.ToString(CultureInfo.InvariantCulture);

    private static string Authority(string scheme, string host, string? port) =>
        port == null ? scheme + "://" + host : scheme + "://" + host + ":" + port;
}
