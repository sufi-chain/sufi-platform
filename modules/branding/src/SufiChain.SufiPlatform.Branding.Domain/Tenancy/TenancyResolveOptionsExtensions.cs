using System.Collections.Generic;
using System.Linq;
using SufiChain.SufiPlatform.Branding;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.Branding.Tenancy;

/// <summary>
/// Extension methods to wire domain/subdomain tenant resolution from
/// <see cref="BrandingOptions"/> into ABP's <see cref="AbpTenantResolveOptions"/>.
/// </summary>
public static class TenancyResolveOptionsExtensions
{
    /// <summary>
    /// Registers a domain tenant resolver for each base domain / domain format in
    /// <paramref name="configOptions"/>. A miss does not stop the pipeline, so
    /// cookie and header resolvers can still run on canonical hosts.
    /// </summary>
    public static void ConfigureBrandingDomainResolvers(
        this AbpTenantResolveOptions options,
        BrandingOptions configOptions)
    {
        options.ConfigureBrandingDomainResolvers(configOptions, additionalReservedLabels: null);
    }

    /// <summary>
    /// Registers domain resolvers. Reserved labels (console, stage, and any extras) and
    /// multi-label matches do not stop the pipeline, so the console host stays on the host side.
    /// </summary>
    public static void ConfigureBrandingDomainResolvers(
        this AbpTenantResolveOptions options,
        BrandingOptions configOptions,
        IEnumerable<string>? additionalReservedLabels)
    {
        if (configOptions == null)
        {
            return;
        }

        var reserved = TenantHostNameExtractor.CreateReservedLabelSet(additionalReservedLabels);

        foreach (var baseDomain in configOptions.BaseDomains)
        {
            if (string.IsNullOrWhiteSpace(baseDomain))
            {
                continue;
            }

            options.TenantResolvers.Insert(
                0,
                new BrandingDomainTenantResolveContributor(
                    $"{{0}}.{baseDomain.Trim().TrimStart('.')}",
                    reserved));
        }

        foreach (var format in configOptions.DomainFormats)
        {
            if (string.IsNullOrWhiteSpace(format))
            {
                continue;
            }

            options.TenantResolvers.Insert(
                0,
                new BrandingDomainTenantResolveContributor(format, reserved));
        }
    }

    /// <summary>
    /// Moves <see cref="CookieTenantResolveContributor"/> ahead of domain resolvers so manual
    /// tenant switching via the <c>__tenant</c> cookie works during local development.
    /// </summary>
    public static void PrioritizeCookieTenantResolver(this AbpTenantResolveOptions options)
    {
        var cookie = options.TenantResolvers
            .OfType<CookieTenantResolveContributor>()
            .FirstOrDefault();

        if (cookie == null)
        {
            return;
        }

        options.TenantResolvers.Remove(cookie);
        options.TenantResolvers.Insert(0, cookie);
    }
}
