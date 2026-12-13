using System.Collections.Generic;

using System.Linq;

using System.Text.Json;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare

{

    /// <summary>

    /// Product defaults and copy helpers for hooshvare RAG runtime options.

    /// Empty/null persisted values fall back to these constants. Admin create/edit/playground

    /// UIs can override them per hooshvare.

    /// </summary>

    public static class HooshvareRagRuntimeOptionsDefaults

    {

        public const string KnowledgeBaseSourceName = HooshvareRagSourceNames.HelpDeskKnowledgeBase;



        /// <summary>

        /// Question-to-passage floor for hooshvare RAG search. The vector-store provider default of

        /// <c>0.7</c> is a near-duplicate cutoff; a normal chat question against indexed chunks

        /// often scores <c>0.4–0.65</c> and was dropped while the KB smoke probe (article text at

        /// <c>0.1</c>) still reported ready.

        /// </summary>

        public const float SearchMinSimilarity = 0.35f;



        /// <summary>

        /// Floor used when expanding a hit article so sibling chunks of the same

        /// <c>articleId</c> (the rest of an 8-chunk product brief, for example) are

        /// included. Matches the KnowledgeBase smoke probe, but stays scoped to the hit article.

        /// </summary>

        public const float ArticleExpandMinSimilarity = 0.1f;



        public const int ArticleExpandMaxResults = 8;



        public const int DefaultTopK = 5;



        /// <summary>

        /// After a knowledge-base route failure (embedding/vector search), skip further RAG

        /// searches for this tenant and indexing workspace until the cache entry expires.

        /// A later successful HelpDesk RAG smoke test closes the circuit immediately.

        /// </summary>

        public static readonly System.TimeSpan RagCircuitCooldown = System.TimeSpan.FromMinutes(5);



        public static readonly System.TimeSpan SessionMemorySlidingExpiration = System.TimeSpan.FromHours(2);



        public const int SessionMemoryMaxCharacters = 1500;



        public static string? CapSessionMemory(string? memory)

        {

            if (string.IsNullOrWhiteSpace(memory))

            {

                return null;

            }



            var text = memory.Trim();

            if (text.Length <= SessionMemoryMaxCharacters)

            {

                return text;

            }



            var length = char.IsHighSurrogate(text[SessionMemoryMaxCharacters - 1])

                ? SessionMemoryMaxCharacters - 1

                : SessionMemoryMaxCharacters;

            return text.Substring(0, length).TrimEnd();

        }



        public const string RagUnavailableNotice =

            "Knowledge-base retrieval is temporarily unavailable. Do not claim articles were read or that documented facts were verified. Answer from conversation memory and general knowledge. If the user asked for documented product facts, state that the knowledge base is temporarily unavailable.";



        /// <summary>

        /// Applies the KnowledgeBase source and project filter when RAG is enabled together with at least

        /// one bound project and no explicit source was stored. An already stored source, including a

        /// non-KnowledgeBase source, keeps its saved <see cref="HooshvareRuntimeOptions.RagFilterByProjectId"/>.

        /// </summary>

        public static HooshvareRuntimeOptions ApplyProjectRagDefaults(

            HooshvareRuntimeOptions options,

            IEnumerable<System.Guid>? ragProjectIds)

        {

            if (options == null)

            {

                throw new System.ArgumentNullException(nameof(options));

            }



            options.RagSourceName = HooshvareRagSourceNames.Normalize(options.RagSourceName);

            if (!options.UseRag)

            {

                return options;

            }



            var hasProjects = ragProjectIds != null && ragProjectIds.Any(id => id != System.Guid.Empty);

            if (!hasProjects)

            {

                return options;

            }



            if (string.IsNullOrWhiteSpace(options.RagSourceName))

            {

                options.RagSourceName = KnowledgeBaseSourceName;

                options.RagFilterByProjectId = true;

            }



            return options;

        }



        public static float ResolveSearchMinSimilarity(float? value) =>

            value is >= 0f and <= 1f ? value.Value : SearchMinSimilarity;



        public static float ResolveArticleExpandMinSimilarity(float? value) =>

            value is >= 0f and <= 1f ? value.Value : ArticleExpandMinSimilarity;



        public static int ResolveTopK(int? value) =>

            value is >= 1 ? value.Value : DefaultTopK;



        public static int ResolveArticleExpandMaxResults(int? value, int? ragTopK)

        {

            var expand = value is >= 1 ? value.Value : ArticleExpandMaxResults;

            return System.Math.Max(ResolveTopK(ragTopK), expand);

        }



        public static Dictionary<string, string> NormalizeMetadataFilters(

            IReadOnlyDictionary<string, string>? filters)

        {

            var result = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);

            if (filters == null || filters.Count == 0)

            {

                return result;

            }



            foreach (var (key, value) in filters)

            {

                if (string.IsNullOrWhiteSpace(key) || value == null)

                {

                    continue;

                }



                result[key.Trim()] = value.Trim();

            }



            return result;

        }



        public static bool TryParseMetadataFiltersJson(string? json, out Dictionary<string, string> filters)

        {

            filters = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);

            if (string.IsNullOrWhiteSpace(json))

            {

                return true;

            }



            try

            {

                var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json);

                if (parsed == null)

                {

                    return false;

                }



                filters = NormalizeMetadataFilters(parsed);

                return true;

            }

            catch (JsonException)

            {

                return false;

            }

        }



        public static string FormatMetadataFiltersJson(IReadOnlyDictionary<string, string>? filters)

        {

            var normalized = NormalizeMetadataFilters(filters);

            return normalized.Count == 0

                ? string.Empty

                : JsonSerializer.Serialize(normalized, new JsonSerializerOptions { WriteIndented = true });

        }



        public static bool MetadataFiltersEqual(

            IReadOnlyDictionary<string, string>? left,

            IReadOnlyDictionary<string, string>? right)

        {

            var a = NormalizeMetadataFilters(left);

            var b = NormalizeMetadataFilters(right);

            if (a.Count != b.Count)

            {

                return false;

            }



            foreach (var (key, value) in a)

            {

                if (!b.TryGetValue(key, out var other) || other != value)

                {

                    return false;

                }

            }



            return true;

        }



        public static void ApplyEditableRag(HooshvareRuntimeOptions options, HooshvareEditableConfigurationDto configuration)

        {

            options.UseRag = configuration.UseRag;

            options.RagTopK = configuration.RagTopK;

            options.RagMinSimilarity = configuration.RagMinSimilarity;

            options.RagArticleExpandMinSimilarity = configuration.RagArticleExpandMinSimilarity;

            options.RagArticleExpandMaxResults = configuration.RagArticleExpandMaxResults;

            options.RagFilterByProjectId = configuration.RagFilterByProjectId;

            options.RagMetadataFilters = NormalizeMetadataFilters(configuration.RagMetadataFilters);

            if (!string.IsNullOrWhiteSpace(configuration.RagSourceName))

            {

                options.RagSourceName = HooshvareRagSourceNames.Normalize(configuration.RagSourceName);

            }

        }



        public static void CopyRagFields(

            HooshvareEditableConfigurationDto target,

            HooshvareEditableConfigurationDto source)

        {

            target.UseRag = source.UseRag;

            target.RagTopK = source.RagTopK;

            target.RagMinSimilarity = source.RagMinSimilarity;

            target.RagArticleExpandMinSimilarity = source.RagArticleExpandMinSimilarity;

            target.RagArticleExpandMaxResults = source.RagArticleExpandMaxResults;

            target.RagSourceName = HooshvareRagSourceNames.Normalize(source.RagSourceName);

            target.RagFilterByProjectId = source.RagFilterByProjectId;

            target.RagMetadataFilters = NormalizeMetadataFilters(source.RagMetadataFilters);

        }

    }

}

