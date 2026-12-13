using SufiChain.SufiPlatform.SufiForms;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiForms.Fill;

public interface IFormFillDefinitionReader
{
    Task<FormDefinition> GetPublishedAsync(string formKey, CancellationToken cancellationToken = default);
}

public class FormFillDefinitionReader : IFormFillDefinitionReader, ITransientDependency
{
    private readonly IFormDefinitionRepository _definitions;

    public FormFillDefinitionReader(IFormDefinitionRepository definitions)
    {
        _definitions = definitions;
    }

    public virtual async Task<FormDefinition> GetPublishedAsync(string formKey, CancellationToken cancellationToken = default)
    {
        var definition = await _definitions.GetByKeyAsync(formKey, includeDetails: true, cancellationToken);
        if (!definition.IsActive || definition.PublishState != FormPublishState.Published)
        {
            throw new BusinessException(definition.PublishState == FormPublishState.Archived
                ? SufiFormsErrorCodes.FormDefinitionArchived
                : SufiFormsErrorCodes.FormDefinitionNotPublished)
                .WithData("formKey", formKey);
        }

        return definition;
    }
}
