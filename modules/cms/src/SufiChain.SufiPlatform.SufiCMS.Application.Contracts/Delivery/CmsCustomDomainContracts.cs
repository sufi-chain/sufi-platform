using SufiChain.SufiPlatform.SufiCMS;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public class CmsCustomDomainDto
{
    public Guid Id { get; set; }
    public string Host { get; set; } = string.Empty;
    public CmsCustomDomainStatus Status { get; set; }
    public string VerificationToken { get; set; } = string.Empty;
    public string TxtRecord { get; set; } = string.Empty;
    public DateTime? VerifiedAt { get; set; }
}

public class AddCmsCustomDomainDto
{
    public string Host { get; set; } = string.Empty;
}

public interface ICmsCustomDomainAppService : IApplicationService
{
    Task<List<CmsCustomDomainDto>> GetListAsync();

    Task<CmsCustomDomainDto> AddAsync(AddCmsCustomDomainDto input);

    Task<CmsCustomDomainDto> VerifyAsync(Guid id);

    Task DeleteAsync(Guid id);
}
