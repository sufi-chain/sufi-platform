using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiCMS.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Users;
using SufiChain.SufiPlatform.UI.Users;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor;

/// <summary>
/// Services that turn a draft into the preview page. PanelHost cannot load
/// <see cref="SufiCMSPublicBlazorModule"/>, because that module adds <c>@page "/"</c>
/// to the console router. The admin module registers this same set for
/// <c>/panel/cms/preview</c>.
/// </summary>
public static class CmsPublicPreviewServices
{
    public static void Add(IServiceCollection services)
    {
        services.TryAddSingleton<CmsPageComposer>();
        services.TryAddTransient<ICmsBlockHtmlRenderer, CmsBlockHtmlRenderer>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ICmsBlockProvider, CoreCmsBlockProvider>());
        services.TryAddTransient<CmsFormBlockValueSource>();
        services.TryAddEnumerable(ServiceDescriptor.Transient<ICmsBlockParameterValueSource, CmsFormBlockValueSource>());
        // TryAdd leaves a host that already replaced ICurrentUserAccessor in place.
        services.TryAddScoped<ICurrentUserAccessor, AbpCurrentUserAccessor>();
    }
}
