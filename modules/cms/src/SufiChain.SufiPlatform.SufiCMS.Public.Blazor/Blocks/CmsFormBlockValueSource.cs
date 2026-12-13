using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCMS.Blocks;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Integration;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>
/// sufi-chain#340: the current tenant's published, active forms as values for the form block's <c>form</c> key.
/// The integration service lists published forms for the current tenant. The Forms app service is the fallback.
/// </summary>
[ExposeServices(typeof(ICmsBlockParameterValueSource), typeof(CmsFormBlockValueSource))]
public class CmsFormBlockValueSource : ICmsBlockParameterValueSource, ITransientDependency
{
    public const int MaxForms = 100;

    private readonly IServiceProvider _services;

    public CmsFormBlockValueSource(IServiceProvider services)
    {
        _services = services;
    }

    public CmsBlockParameterKind Kind => CmsBlockParameterKind.FormId;

    public virtual async Task<IReadOnlyList<CmsBlockParameterValue>> GetValuesAsync()
    {
        // Published forms are public page content. The integration service lists them for the
        // current tenant without the Forms admin permission. A host without Forms has nothing to offer.
        var integration = _services.GetService<IFormDefinitionIntegrationService>();
        if (integration != null)
        {
            return (await integration.GetPublishedListAsync())
                .Where(form => !string.IsNullOrWhiteSpace(form.Key))
                .Take(MaxForms)
                .Select(ToValue)
                .ToList();
        }

        var forms = _services.GetService<IFormDefinitionAppService>();
        if (forms == null)
        {
            return Array.Empty<CmsBlockParameterValue>();
        }

        var result = await forms.GetListAsync(new GetFormDefinitionsInput
        {
            PublishState = FormPublishState.Published,
            IsActive = true,
            MaxResultCount = MaxForms
        });

        return result.Items
            .Where(form => !string.IsNullOrWhiteSpace(form.Key))
            .Select(ToValue)
            .ToList();
    }

    private static CmsBlockParameterValue ToValue(FormDefinitionListItemDto form) =>
        new()
        {
            Value = form.Key,
            Label = string.IsNullOrWhiteSpace(form.DisplayName) ? form.Name : form.DisplayName
        };
}
