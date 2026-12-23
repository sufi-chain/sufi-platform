using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Integration;

namespace SufiChain.SufiPlatform.SufiForms.Integration;

public class FormDefinitionIntegrationService : SufiApplicationService, IFormDefinitionIntegrationService
{
    protected IFormDefinitionRepository Repository { get; }

    public FormDefinitionIntegrationService(IFormDefinitionRepository repository)
    {
        Repository = repository;
        LocalizationResource = typeof(Localization.SufiFormsResource);
    }

    public virtual async Task<FormDefinitionDto?> FindByKeyAsync(string formKey)
    {
        var entity = await Repository.FindByKeyAsync(formKey, includeDetails: true);
        if (entity == null || !entity.IsActive || entity.PublishState != FormPublishState.Published)
        {
            return null;
        }

        return ObjectMapper.Map<FormDefinition, FormDefinitionDto>(entity);
    }

    public virtual async Task<List<FormDefinitionListItemDto>> GetPublishedListAsync()
    {
        var items = await Repository.GetPublishedAsync(includeDetails: false);
        return ObjectMapper.Map<List<FormDefinition>, List<FormDefinitionListItemDto>>(items);
    }
}
