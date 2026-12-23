using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Integration;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>
/// Embeds a published Forms definition (interactive island). Attributes: <c>form</c> (form key, required),
/// <c>show-title</c>, <c>show-description</c>, <c>submit-label</c>, <c>success-message</c>.
/// The editor preview shows disabled fields. It does not mount <c>SufiDynamicForm</c>, which would create records.
/// </summary>
public partial class FormBlock : CmsBlockComponentBase
{
    protected string? FormKey => Attr("form");

    protected IReadOnlyList<FormFieldDto> PreviewFields { get; private set; } = Array.Empty<FormFieldDto>();

    protected override async Task OnParametersSetAsync()
    {
        PreviewFields = Array.Empty<FormFieldDto>();
        if (!Context.IsPreview || string.IsNullOrEmpty(FormKey))
        {
            return;
        }

        try
        {
            var definition = await ReadPublishedFormAsync(FormKey);
            if (definition == null)
            {
                return;
            }

            PreviewFields = definition.Fields
                .Where(field => field.FieldType != FormFieldType.Hidden
                                && field.FieldType != FormFieldType.Section
                                && field.FieldType != FormFieldType.Divider)
                .OrderBy(field => field.DisplayOrder)
                .ToList();
        }
        catch (Exception)
        {
            PreviewFields = Array.Empty<FormFieldDto>();
        }
    }

    /// <summary>
    /// Published form fields for the preview. The integration service is the cross-module read;
    /// the Forms admin service is only a fallback when that service is not in the host.
    /// </summary>
    private async Task<FormDefinitionDto?> ReadPublishedFormAsync(string formKey)
    {
        var integration = ScopedServices.GetService<IFormDefinitionIntegrationService>();
        if (integration != null)
        {
            return PublishedOrNull(await integration.FindByKeyAsync(formKey));
        }

        var forms = ScopedServices.GetService<IFormDefinitionAppService>();
        return forms == null ? null : PublishedOrNull(await forms.GetByKeyAsync(formKey));
    }

    private static FormDefinitionDto? PublishedOrNull(FormDefinitionDto? definition)
    {
        if (definition == null ||
            !definition.IsActive ||
            definition.PublishState != FormPublishState.Published)
        {
            return null;
        }

        return definition;
    }
}
