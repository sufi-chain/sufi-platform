using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Volo.Abp;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.Branding.Tenancy;

/// <summary>
/// Resolves a tenant from a host-name pattern such as <c>{0}.sufiplatform.local</c>.
/// Unlike ABP <see cref="DomainTenantResolveContributor"/>, a non-matching host does
/// not set <see cref="ITenantResolveContext.Handled"/>, so cookie/header resolvers
/// can still select a tenant on canonical hosts like localhost.
/// </summary>
public class BrandingDomainTenantResolveContributor : HttpTenantResolveContributorBase
{
    public const string ContributorName = "BrandingDomain";

    private static readonly string[] ProtocolPrefixes = { "http://", "https://" };

    private readonly string _domainFormat;
    private readonly IReadOnlySet<string> _reservedLabels;

    public BrandingDomainTenantResolveContributor(string domainFormat)
        : this(domainFormat, null)
    {
    }

    public BrandingDomainTenantResolveContributor(string domainFormat, IReadOnlySet<string>? reservedLabels)
    {
        _domainFormat = domainFormat.RemovePreFix(ProtocolPrefixes);
        _reservedLabels = reservedLabels ?? TenantHostNameExtractor.CreateReservedLabelSet();
    }

    public override string Name => ContributorName;

    protected override Task<string?> GetTenantIdOrNameFromHttpContextOrNullAsync(
        ITenantResolveContext context,
        HttpContext httpContext)
    {
        if (!httpContext.Request.Host.HasValue)
        {
            return Task.FromResult<string?>(null);
        }

        if (!TenantHostNameExtractor.TryExtractTenantLabel(
                httpContext.Request.Host.Value,
                _domainFormat,
                _reservedLabels,
                out var tenantLabel))
        {
            return Task.FromResult<string?>(null);
        }

        context.Handled = true;
        return Task.FromResult<string?>(tenantLabel);
    }
}
