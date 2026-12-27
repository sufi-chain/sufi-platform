using Volo.Abp;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ai;

/// <summary>
/// Cross-module catalog and validation contract for hooshvares that consume
/// HelpDesk project RAG indexes.
/// </summary>
[IntegrationService]
public interface IHelpDeskRagProjectCatalogIntegrationService : IApplicationService
{
    /// <summary>
    /// Lists projects visible to the current tenant that are eligible for the
    /// specified hooshvare and source.
    /// </summary>
    Task<List<HelpDeskRagProjectDto>> GetProjectsAsync(
        Guid hooshvareId,
        string sourceName = HelpDeskRagSourceNames.KnowledgeBase);

    /// <summary>
    /// Lists tenant-visible HelpDesk projects for hooshvare create/edit before a
    /// hooshvare id exists. Binding status is always false.
    /// </summary>
    Task<List<HelpDeskRagProjectDto>> GetCatalogAsync(
        string sourceName = HelpDeskRagSourceNames.KnowledgeBase);

    /// <summary>
    /// Validates project bindings before a hooshvare configuration is saved or
    /// used for retrieval.
    /// </summary>
    Task<ValidateHelpDeskRagProjectsResultDto> ValidateAsync(
        Guid hooshvareId,
        List<Guid> projectIds,
        string sourceName = HelpDeskRagSourceNames.KnowledgeBase);
}
