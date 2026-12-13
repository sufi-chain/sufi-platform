using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiCMS.Media;
using Volo.Abp.DependencyInjection;
using Volo.Abp.UI.Navigation.Urls;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Editors;

/// <summary>
/// Copyable media URL. <see cref="IAppUrlProvider"/> reads the Public application root,
/// not the console or PanelHost origin the editor is open on.
/// </summary>
public class CmsPublicMediaLinks : ITransientDependency
{
    private readonly IAppUrlProvider _appUrls;
    private readonly IOptions<AppUrlOptions> _appUrlOptions;
    private readonly IOptions<CmsPublicHostOptions> _hosts;
    private readonly ICmsTenantPublicHostSource _tenants;

    public CmsPublicMediaLinks(
        IAppUrlProvider appUrls,
        IOptions<AppUrlOptions> appUrlOptions,
        IOptions<CmsPublicHostOptions> hosts,
        ICmsTenantPublicHostSource tenants)
    {
        _appUrls = appUrls;
        _appUrlOptions = appUrlOptions;
        _hosts = hosts;
        _tenants = tenants;
    }

    public virtual async Task<string> GetAbsoluteAsync(Guid fileId, string? fileName)
    {
        var template = _appUrlOptions.Value.Applications[CmsPublicMediaUrl.PublicAppName].RootUrl;
        string? resolved = null;
        if (!string.IsNullOrWhiteSpace(template))
        {
            try
            {
                resolved = await _appUrls.GetUrlOrNullAsync(CmsPublicMediaUrl.PublicAppName, urlName: null);
            }
            catch (Exception)
            {
                resolved = null;
            }
        }

        var tenant = await _tenants.GetCurrentAsync();
        var root = !string.IsNullOrWhiteSpace(resolved) ? resolved : template;
        return CmsPublicMediaUrl.Absolute(
            editorOrigin: null,
            root,
            tenant.Label,
            tenant.CustomDomain,
            fileId,
            fileName,
            _hosts.Value.BaseDomain,
            _hosts.Value.Scheme);
    }
}
