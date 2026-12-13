using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare
{
    /// <summary>
    /// File-manager placement and file properties for the <see cref="HooshvareRagSourceNames.HooshvareKnowledgeBase"/> source.
    /// Files live in the existing AI structure under <see cref="RootPath"/>, one folder per hooshvare.
    /// </summary>
    public static class HooshvareKnowledgeLibraryConsts
    {
        /// <summary>Must equal <c>AIFileStructureKeys.AI</c>.</summary>
        public const string StructureKey = "AI";

        public const string RootPath = "/AI/Hooshvares";

        /// <summary>Business key stored as the <see cref="RootPath"/> folder name, resolved through the AI structure resource.</summary>
        public const string RootFolderNameKey = "Structure:AI:Folder:Hooshvares";

        /// <summary>Localization resource of the AI file structure.</summary>
        public const string RootFolderResourceName = "AI";

        /// <summary>Entity type on uploaded originals and derived Markdown files; the entity id is the hooshvare id.</summary>
        public const string EntityType = "Hooshvare.KnowledgeFile";

        public const string StatusProperty = "HooshvareKnowledge.Status";
        public const string ErrorProperty = "HooshvareKnowledge.Error";
        public const string ErrorDataProperty = "HooshvareKnowledge.ErrorData";
        public const string DerivedFileIdProperty = "HooshvareKnowledge.DerivedFileId";
        public const string DerivedFromFileIdProperty = "HooshvareKnowledge.DerivedFromFileId";
        public const string ChunkCountProperty = "HooshvareKnowledge.ChunkCount";
        public const string IndexedAtProperty = "HooshvareKnowledge.IndexedAt";

        /// <summary>SHA-256 (hex) of the original content the derived Markdown was produced from.</summary>
        public const string ContentHashProperty = "HooshvareKnowledge.ContentHash";
        public const string ConverterVersionProperty = "HooshvareKnowledge.ConverterVersion";
        public const string ConversionTokensProperty = "HooshvareKnowledge.ConversionTokens";
        public const string ConversionCallsProperty = "HooshvareKnowledge.ConversionCalls";
        public const string SkippedPartsProperty = "HooshvareKnowledge.SkippedParts";

        /// <summary>
        /// Bump when conversion output changes (prompts, handlers, normalization) so a plain reindex reconverts
        /// instead of reusing Markdown produced by the older pipeline.
        /// </summary>
        public const string ConverterVersion = "1";

        /// <summary>Metadata keys stored on vector payloads for this source.</summary>
        public const string HooshvareIdMetadataKey = "hooshvareId";
        public const string FileIdMetadataKey = "fileId";

        public static IReadOnlyList<string> MarkdownExtensions { get; } = new[] { ".md", ".markdown" };
        public static IReadOnlyList<string> TextExtensions { get; } = new[] { ".txt" };
        public static IReadOnlyList<string> WordExtensions { get; } = new[] { ".docx" };
        public static IReadOnlyList<string> SpreadsheetExtensions { get; } = new[] { ".xlsx", ".xls" };
        public static IReadOnlyList<string> PdfExtensions { get; } = new[] { ".pdf" };
        public static IReadOnlyList<string> ImageExtensions { get; } = new[] { ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp" };

        public static IReadOnlyList<string> SupportedExtensions { get; } = MarkdownExtensions
            .Concat(TextExtensions)
            .Concat(WordExtensions)
            .Concat(SpreadsheetExtensions)
            .Concat(PdfExtensions)
            .Concat(ImageExtensions)
            .ToArray();

        /// <summary>Value for the HTML file input <c>accept</c> attribute.</summary>
        public static string AcceptAttribute { get; } = string.Join(",", SupportedExtensions);

        /// <summary>Folder path segment for a hooshvare. Uses the stable key; falls back to the id for legacy rows without one.</summary>
        public static string GetFolderSegment(string? hooshvareKey, Guid hooshvareId)
        {
            var source = string.IsNullOrWhiteSpace(hooshvareKey) ? hooshvareId.ToString("N") : hooshvareKey.Trim();
            var invalid = Path.GetInvalidFileNameChars();
            var chars = source
                .Select(ch => invalid.Contains(ch) || ch == '/' || ch == '\\' || char.IsWhiteSpace(ch) ? '-' : ch)
                .ToArray();
            return new string(chars);
        }

        public static string GetFolderPath(string? hooshvareKey, Guid hooshvareId) =>
            RootPath + "/" + GetFolderSegment(hooshvareKey, hooshvareId);

        public static bool IsSupported(string? fileName) =>
            SupportedExtensions.Contains(GetExtension(fileName), StringComparer.OrdinalIgnoreCase);

        public static bool IsMarkdown(string? fileName) =>
            MarkdownExtensions.Contains(GetExtension(fileName), StringComparer.OrdinalIgnoreCase);

        public static string GetExtension(string? fileName) =>
            string.IsNullOrWhiteSpace(fileName) ? string.Empty : Path.GetExtension(fileName).ToLowerInvariant();
    }

    public enum HooshvareKnowledgeFileStatus
    {
        Pending = 0,
        Processing = 1,
        Indexed = 2,
        Failed = 3
    }
}
