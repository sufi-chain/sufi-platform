namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge.Conversion;

/// <summary>
/// Model-facing prompts for knowledge conversion. They are instructions to the model, not user-visible text.
/// </summary>
public static class HooshvareKnowledgePrompts
{
    public const string Transcription =
        """
        Transcribe all content of this image into Markdown.
        Rules:
        - Transcribe verbatim in the original language (Persian, Arabic, English, or mixed). Never translate or summarize.
        - Output Unicode text in logical reading order, never visually reversed.
        - Keep the Persian zero-width non-joiner (half-space) where words use it, for example "می‌شود".
        - Keep digits exactly as they appear.
        - Use Markdown headings for titles, lists for lists, and Markdown tables for tables.
        - Describe charts, figures, and photos briefly in the document's language, prefixed with "> ".
        - Output only the Markdown, with no preamble, commentary, or code fences.
        - If the image has no readable content, output nothing.
        """;

    public const string PdfPageHintPrefix =
        """

        Text extracted from this page by a PDF parser follows. It may have reversed Persian letters, wrong word order,
        or missing characters. Use it only as an unreliable hint for spelling; the image is authoritative.
        ---
        """;

    public const string PdfTextCleanup =
        """
        You convert raw text extracted from PDF pages into clean Markdown.
        Rules:
        - Keep every piece of content in its original language. Never translate, summarize, or add content.
        - Restore headings, lists, and tables as Markdown where the structure is evident.
        - Join lines that were broken only by the page layout; remove repeated page headers, footers, and page numbers.
        - Keep the "<!-- page N -->" markers exactly where they are.
        - Output only the Markdown, with no preamble, commentary, or code fences.
        """;
}
