namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public interface IHooshvareRagMetadataContributor
{
    void Contribute(HooshvareRagRetrievalRequest request, IDictionary<string, string> metadataFilters);
}
