using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiForms.Integration;

/// <summary>
/// Integration service for consuming published form definitions across module boundaries.
/// Exposed via <c>ExposeIntegrationServices = true</c> in microservice hosts.
/// </summary>
[IntegrationService]
public interface IFormDefinitionIntegrationService : IApplicationService
{
    /// <summary>Returns a published form definition by its stable key.</summary>
    Task<FormDefinitionDto?> FindByKeyAsync(string formKey);

    /// <summary>Returns all published, active form definitions for the current tenant.</summary>
    Task<List<FormDefinitionListItemDto>> GetPublishedListAsync();
}
