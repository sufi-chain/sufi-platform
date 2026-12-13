using System;
using System.Collections.Generic;
using System.Linq;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare
{
    /// <summary>
    /// Which hooshvare purposes are staff-facing and may therefore retrieve internal HelpDesk KB articles.
    /// Every other purpose, including an unknown or unset key, is customer-facing and fails closed to public
    /// articles (sufi-chain#549). Shared so the audience contributor and the retrieval service's fallback
    /// cannot drift apart.
    /// </summary>
    public static class HooshvareRagAudience
    {
        /// <summary>
        /// Prefix shared by every HelpDesk and LiveChat hooshvare key. A key with this prefix and no explicit
        /// RAG source still belongs to the HelpDesk knowledge base.
        /// </summary>
        public const string HelpDeskHooshvareKeyPrefix = "SufiHelpDesk:";

        // IReadOnlyCollection rather than IReadOnlySet: this assembly targets netstandard2.1, which has no IReadOnlySet.
        public static IReadOnlyCollection<string> StaffHooshvareKeys { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            PlatformHooshvareKeys.HelpDeskAgentReply,
            PlatformHooshvareKeys.HelpDeskTicketTriage,
            PlatformHooshvareKeys.HelpDeskKbDraft,
            PlatformHooshvareKeys.HelpDeskKbArticleEditor,
            PlatformHooshvareKeys.ChatOperatorReply
        };

        public static bool IsStaffAudience(string? hooshvareKey)
        {
            return !string.IsNullOrWhiteSpace(hooshvareKey)
                   && StaffHooshvareKeys.Any(key => string.Equals(key, hooshvareKey.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// True when a request reads the HelpDesk knowledge base, either by explicit source name or by the
        /// HelpDesk/LiveChat key prefix when no source is set.
        /// </summary>
        public static bool TargetsHelpDeskKnowledgeBase(string? ragSourceName, string? hooshvareKey)
        {
            if (!string.IsNullOrWhiteSpace(ragSourceName))
            {
                return HooshvareRagSourceNames.IsHelpDeskKnowledgeBase(ragSourceName);
            }

            return !string.IsNullOrWhiteSpace(hooshvareKey)
                   && hooshvareKey.Trim().StartsWith(HelpDeskHooshvareKeyPrefix, StringComparison.OrdinalIgnoreCase);
        }
    }
}
