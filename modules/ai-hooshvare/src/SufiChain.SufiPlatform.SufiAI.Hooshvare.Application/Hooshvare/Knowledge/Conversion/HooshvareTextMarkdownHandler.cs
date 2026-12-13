using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge.Conversion;

/// <summary>Markdown passes through; plain text keeps its paragraphs. No LLM is involved.</summary>
[ExposeServices(typeof(IHooshvareFileToMarkdownHandler))]
public class HooshvareTextMarkdownHandler : IHooshvareFileToMarkdownHandler, ITransientDependency
{
    public virtual bool CanHandle(string extension, string mimeType) =>
        HooshvareKnowledgeLibraryConsts.MarkdownExtensions.Contains(extension)
        || HooshvareKnowledgeLibraryConsts.TextExtensions.Contains(extension)
        || (string.IsNullOrEmpty(extension) && mimeType.StartsWith("text/", StringComparison.OrdinalIgnoreCase));

    public virtual Task<string> ConvertAsync(HooshvareMarkdownConversionRequest request, CancellationToken cancellationToken = default)
    {
        var text = HooshvareTextDecoder.Decode(request.Content);
        return Task.FromResult(text);
    }
}
