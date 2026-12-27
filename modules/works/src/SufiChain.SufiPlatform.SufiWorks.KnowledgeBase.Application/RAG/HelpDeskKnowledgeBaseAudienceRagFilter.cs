using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.RAG;

/// <summary>
/// Decides which knowledge base articles a hooshvare may retrieve, by audience.
/// Staff-facing purposes (listed in <see cref="StaffHooshvareKeys"/>) may use internal and public
/// articles. Every other purpose, including an unknown or unset key, gets public articles only (fail closed).
/// Private articles are never indexed, so they can't come back for anyone.
/// </summary>
// Exposed under IHooshvareRagMetadataContributor by HooshvareRagMetadataContributorExposure: the interface
// name matches no class name, so ABP's default convention registered only the class itself and the
// retrieval service's contributor list resolved empty (sufi-chain#549).
public class HelpDeskKnowledgeBaseAudienceRagFilter : IHooshvareRagMetadataContributor, ITransientDependency
{
    public const string VisibilityMetadataKey = HooshvareRagMetadataFilters.Visibility;

    /// <summary>Prefix shared by every HelpDesk and LiveChat hooshvare key.</summary>
    public const string HelpDeskHooshvareKeyPrefix = HooshvareRagAudience.HelpDeskHooshvareKeyPrefix;

    public static IReadOnlyCollection<string> StaffHooshvareKeys => HooshvareRagAudience.StaffHooshvareKeys;

    public virtual void Contribute(HooshvareRagRetrievalRequest request, IDictionary<string, string> metadataFilters)
    {
        if (!AppliesTo(request.Options.RagSourceName, request.HooshvareKey))
        {
            return;
        }

        if (IsStaffAudience(request.HooshvareKey))
        {
            return;
        }

        // Overwrites any configured visibility filter, so configuration can't widen a customer-facing purpose.
        metadataFilters[VisibilityMetadataKey] = HooshvareRagMetadataFilters.PublicVisibility;
    }

    public static bool IsStaffAudience(string? hooshvareKey)
    {
        return HooshvareRagAudience.IsStaffAudience(hooshvareKey);
    }

    /// <summary>
    /// Applies when the source is explicitly the HelpDesk KB, or when no source is set and the hooshvare
    /// belongs to HelpDesk or LiveChat (key prefix <see cref="HelpDeskHooshvareKeyPrefix"/>). Hooshvares of
    /// other modules (CMS, Forms, chat, ...) with no source set are left alone, and a hooshvare's private
    /// knowledge library is a different source, so it is not affected either.
    /// </summary>
    protected virtual bool AppliesTo(string? ragSourceName, string? hooshvareKey)
    {
        return HooshvareRagAudience.TargetsHelpDeskKnowledgeBase(ragSourceName, hooshvareKey);
    }
}
