using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// Anonymous read and submit for a published, active form in the current tenant.
/// </summary>
public interface IPublicFormAppService : IApplicationService
{
    Task<FormDefinitionDto?> GetPublishedByKeyAsync(string formKey);

    Task<FormRecordDto> SubmitAsync(string formKey, PublicFormSubmitInput input);
}
