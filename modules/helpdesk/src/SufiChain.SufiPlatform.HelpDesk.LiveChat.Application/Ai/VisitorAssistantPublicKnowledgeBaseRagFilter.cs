using SufiChain.SufiPlatform.HelpDesk.LiveChat.Hooshvare;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Ai;

/// <summary>
/// Limits the visitor assistant to the current project's publicly visible articles.
/// The project id is written into the search filters, so a shared workspace cannot
/// return another project's chunks. Change
/// <see cref="HelpDeskConsts.VisitorAssistantQuotesPubliclyVisibleArticlesOnly"/> to also
/// quote articles an anonymous visitor cannot read.
/// </summary>
// Exposed under IHooshvareRagMetadataContributor by HooshvareRagMetadataContributorExposure (sufi-chain#549).
public class VisitorAssistantPublicKnowledgeBaseRagFilter : IHooshvareRagMetadataContributor, ITransientDependency
{
    public void Contribute(HooshvareRagRetrievalRequest request, IDictionary<string, string> metadataFilters)
    {
        if (!string.Equals(request.HooshvareKey, HelpDeskVisitorSupportHooshvareKeys.Key, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        HelpDeskVisitorAssistantQuoting.Apply(metadataFilters, ResolveProjectId(request));
    }

    private static Guid? ResolveProjectId(HooshvareRagRetrievalRequest request)
    {
        if (request.ResolvedProjectId is Guid resolved && resolved != Guid.Empty)
        {
            return resolved;
        }

        var context = HooshvareRequestContextMetadata.TryParseContext(request.Input.MetadataJson);
        if (context.TryGetValue(HelpDeskVisitorSupportHooshvareKeys.Context.ProjectId, out var rawProjectId)
            && Guid.TryParse(rawProjectId, out var projectId)
            && projectId != Guid.Empty)
        {
            return projectId;
        }

        return null;
    }
}
