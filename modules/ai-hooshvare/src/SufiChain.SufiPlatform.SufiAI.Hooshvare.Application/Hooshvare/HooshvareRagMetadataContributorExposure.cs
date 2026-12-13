using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Exposes every module's audience filter under <see cref="IHooshvareRagMetadataContributor"/>.
/// <para>
/// ABP's naming convention only exposes an interface whose name matches the class name, so a filter such as
/// <c>HelpDeskKnowledgeBaseAudienceRagFilter</c> was registered only as itself and the retrieval service's
/// <c>IEnumerable&lt;IHooshvareRagMetadataContributor&gt;</c> resolved empty. That silently dropped the
/// visibility filter and let customer-facing purposes retrieve internal help articles (sufi-chain#549).
/// </para>
/// </summary>
public static class HooshvareRagMetadataContributorExposure
{
    public static void Expose(IOnServiceExposingContext context)
    {
        if (context.ImplementationType == null
            || !typeof(IHooshvareRagMetadataContributor).IsAssignableFrom(context.ImplementationType))
        {
            return;
        }

        var serviceIdentifier = new ServiceIdentifier(typeof(IHooshvareRagMetadataContributor));
        if (!context.ExposedTypes.Contains(serviceIdentifier))
        {
            context.ExposedTypes.Add(serviceIdentifier);
        }
    }
}
