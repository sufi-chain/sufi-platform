using SufiChain.SufiPlatform.SufiCMS;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

[Authorize(CMSPermissions.SiteSettings.Default)]
public class CmsCustomDomainAppService : SufiApplicationService, ICmsCustomDomainAppService
{
    private readonly ICmsCustomDomainRepository _domains;
    private readonly ICmsDnsTxtLookup _dns;
    private readonly ICmsPublicHostGate _gate;
    private readonly CmsPublicHostOptions _options;

    public CmsCustomDomainAppService(
        ICmsCustomDomainRepository domains,
        ICmsDnsTxtLookup dns,
        ICmsPublicHostGate gate,
        IOptions<CmsPublicHostOptions> options)
    {
        _domains = domains;
        _dns = dns;
        _gate = gate;
        _options = options.Value;
    }

    public virtual async Task<List<CmsCustomDomainDto>> GetListAsync()
    {
        var domains = await _domains.GetListAsync();
        return domains
            .OrderBy(domain => domain.Host, StringComparer.Ordinal)
            .Select(Map)
            .ToList();
    }

    public virtual async Task<CmsCustomDomainDto> AddAsync(AddCmsCustomDomainDto input)
    {
        var tenantId = RequireTenant();
        var host = CmsPublicHosts.Normalize(input.Host);
        if (string.IsNullOrEmpty(host))
        {
            throw new BusinessException(CMSErrorCodes.CustomDomainInvalid);
        }

        if (!CmsPublicHostDirectory.IsCustomDomain(host, _options.BaseDomain, _options.StageHost))
        {
            throw new BusinessException(CMSErrorCodes.CustomDomainReserved).WithData("host", host);
        }

        if (await _domains.FindByTenantAndHostAsync(tenantId, host) != null)
        {
            throw new BusinessException(CMSErrorCodes.CustomDomainDuplicate).WithData("host", host);
        }

        var domain = new CmsCustomDomain(GuidGenerator.Create(), tenantId, host, GuidGenerator.Create().ToString("N"));
        await _domains.InsertAsync(domain, autoSave: true);
        await _gate.InvalidateAsync();
        return Map(domain);
    }

    public virtual async Task<CmsCustomDomainDto> VerifyAsync(Guid id)
    {
        RequireTenant();
        var domain = await _domains.FindAsync(id);
        if (domain == null)
        {
            throw new BusinessException(CMSErrorCodes.CustomDomainNotFound);
        }

        if (domain.Status != CmsCustomDomainStatus.Verified)
        {
            var verified = await _domains.FindVerifiedByHostAsync(domain.Host);
            if (verified != null && verified.Id != domain.Id)
            {
                throw new BusinessException(CMSErrorCodes.CustomDomainDuplicate).WithData("host", domain.Host);
            }

            var records = await _dns.QueryTxtAsync(domain.Host, DnsTimeout());
            if (!CmsCustomDomainVerification.Matches(records, domain.VerificationToken))
            {
                throw new BusinessException(CMSErrorCodes.CustomDomainTxtMissing).WithData("host", domain.Host);
            }

            domain.MarkVerified(Clock.Now);
            await _domains.UpdateAsync(domain, autoSave: true);
            await _gate.InvalidateAsync();
        }

        return Map(domain);
    }

    public virtual async Task DeleteAsync(Guid id)
    {
        RequireTenant();
        var domain = await _domains.FindAsync(id);
        if (domain == null)
        {
            throw new BusinessException(CMSErrorCodes.CustomDomainNotFound);
        }

        await _domains.DeleteAsync(domain, autoSave: true);
        await _gate.InvalidateAsync();
    }

    protected virtual Guid RequireTenant()
    {
        if (CurrentTenant.Id == null)
        {
            throw new BusinessException(CMSErrorCodes.CustomDomainTenantRequired);
        }

        return CurrentTenant.Id.Value;
    }

    protected virtual TimeSpan DnsTimeout()
    {
        var seconds = _options.DnsLookupSeconds;
        return seconds <= 0 ? TimeSpan.Zero : TimeSpan.FromSeconds(seconds);
    }

    protected virtual CmsCustomDomainDto Map(CmsCustomDomain domain) =>
        new()
        {
            Id = domain.Id,
            Host = domain.Host,
            Status = domain.Status,
            VerificationToken = domain.VerificationToken,
            TxtRecord = CmsCustomDomainVerification.TxtRecord(domain.VerificationToken),
            VerifiedAt = domain.VerifiedAt
        };
}
