using System;
using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare
{
    /// <summary>
    /// Stable RAG source identifiers stored on bindings, runtime options, and vector payloads.
    /// UI surfaces display <see cref="GetDisplayNameKey"/> instead of the raw identifier.
    /// </summary>
    public static class HooshvareRagSourceNames
    {
        /// <summary>Published HelpDesk knowledge-base articles, scoped by bound HelpDesk projects.</summary>
        public const string HelpDeskKnowledgeBase = "HelpDesk.KnowledgeBase";

        /// <summary>Markdown files in the hooshvare's own folder under the AI file structure.</summary>
        public const string HooshvareKnowledgeBase = "Hooshvare.KnowledgeBase";

        /// <summary>
        /// Identifier persisted before the rename to <see cref="HelpDeskKnowledgeBase"/>. Stored runtime
        /// options and bindings may still carry it; <see cref="Normalize"/> maps it forward.
        /// </summary>
        public const string LegacyHelpDeskKnowledgeBase = "KnowledgeBase";

        public const string DisplayNameKeyPrefix = "RagSource:";

        public static IReadOnlyList<string> All { get; } = new[]
        {
            HelpDeskKnowledgeBase,
            HooshvareKnowledgeBase
        };

        public static string GetDisplayNameKey(string sourceName) => DisplayNameKeyPrefix + sourceName;

        /// <summary>Returns the canonical identifier, or <c>null</c> for blank input.</summary>
        public static string? Normalize(string? sourceName)
        {
            if (string.IsNullOrWhiteSpace(sourceName))
            {
                return null;
            }

            var trimmed = sourceName.Trim();
            if (IsHelpDeskKnowledgeBase(trimmed))
            {
                return HelpDeskKnowledgeBase;
            }

            return IsHooshvareKnowledgeBase(trimmed) ? HooshvareKnowledgeBase : trimmed;
        }

        public static bool IsHelpDeskKnowledgeBase(string? sourceName)
        {
            var trimmed = sourceName?.Trim();
            return string.Equals(trimmed, HelpDeskKnowledgeBase, StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, LegacyHelpDeskKnowledgeBase, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsHooshvareKnowledgeBase(string? sourceName) =>
            string.Equals(sourceName?.Trim(), HooshvareKnowledgeBase, StringComparison.OrdinalIgnoreCase);
    }
}
