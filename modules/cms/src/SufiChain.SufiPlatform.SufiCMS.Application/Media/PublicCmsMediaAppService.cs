using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiCMS.Localization;

namespace SufiChain.SufiPlatform.SufiCMS.Media;

[AllowAnonymous]
public class PublicCmsMediaAppService : SufiApplicationService, IPublicCmsMediaAppService
{
    protected IFileStorageTrustedService FileStorage { get; }

    public PublicCmsMediaAppService(IFileStorageTrustedService fileStorage)
    {
        FileStorage = fileStorage;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<CmsMediaContentDto?> GetAsync(Guid fileId)
    {
        var reference = await FileStorage.FindAsync(fileId);
        if (reference == null
            || !string.Equals(reference.StructureKey, CMSConsts.MediaStructureKey, StringComparison.Ordinal)
            || reference.TenantId != CurrentTenant.Id)
        {
            return null;
        }

        var content = await FileStorage.GetContentAsync(fileId);
        return new CmsMediaContentDto
        {
            FileId = fileId,
            FileName = content.FileName,
            MimeType = content.MimeType,
            Content = content.Content
        };
    }
}
