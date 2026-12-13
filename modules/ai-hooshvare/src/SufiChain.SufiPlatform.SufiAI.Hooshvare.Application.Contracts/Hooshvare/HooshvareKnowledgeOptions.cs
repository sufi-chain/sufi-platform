namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare
{
    /// <summary>
    /// Cost limits for the <see cref="HooshvareRagSourceNames.HooshvareKnowledgeBase"/> conversion pipeline.
    /// Bound from <c>SufiAI:Hooshvare:Knowledge</c> (or the legacy <c>AI:Hooshvare:Knowledge</c>).
    /// </summary>
    public class HooshvareKnowledgeOptions
    {
        public const long DefaultMaxFileSizeBytes = 25L * 1024 * 1024;
        public const int DefaultMaxVisionPagesPerPdf = 50;
        public const int DefaultMaxVisionImagesPerDocument = 20;

        /// <summary>Uploads larger than this are rejected before any model call.</summary>
        public long MaxFileSizeBytes { get; set; } = DefaultMaxFileSizeBytes;

        /// <summary>
        /// PDF pages rendered and read by vision per file. Later pages that need rendering fall back to their
        /// extracted text (or are skipped when they have none) and are counted as skipped.
        /// </summary>
        public int MaxVisionPagesPerPdf { get; set; } = DefaultMaxVisionPagesPerPdf;

        /// <summary>Embedded Word images read by vision per file; later images become placeholders.</summary>
        public int MaxVisionImagesPerDocument { get; set; } = DefaultMaxVisionImagesPerDocument;
    }
}
