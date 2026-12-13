namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare
{
    /// <summary>
    /// Metadata filter keys the retrieval pipeline knows by name, shared so a module contributor and the
    /// fail-closed default in <c>HooshvareRagRetrievalService</c> never disagree about a key (sufi-chain#549).
    /// </summary>
    public static class HooshvareRagMetadataFilters
    {
        /// <summary>Visibility carried on indexed HelpDesk KB chunks (<c>Public</c>/<c>Internal</c>).</summary>
        public const string Visibility = "visibility";

        /// <summary>The only visibility a customer-facing purpose may retrieve.</summary>
        public const string PublicVisibility = "Public";
    }
}
